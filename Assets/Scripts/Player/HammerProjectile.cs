using System;
using Sub5Hell.Boss;
using Sub5Hell.Core;
using Sub5Hell.Enemy;
using UnityEngine;

namespace Sub5Hell.Player
{
    /// <summary>
    /// Attach to the HammerProjectile prefab. Requires Rigidbody2D and Collider2D.
    /// Handles fake top-down arc, one wall bounce and enemy damage.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class HammerProjectile : MonoBehaviour
    {
        [SerializeField] private int damage = 1;
        [SerializeField] private float fakeArcHeight = 0.55f;
        [SerializeField] private float fakeGravity = 2.2f;
        [SerializeField] private float maxLifeSeconds = 2.2f;
        [SerializeField] private float spinDegreesPerSecond = 900f;
        [SerializeField] private LayerMask wallLayer;
        [SerializeField] private string wallHitSfx = "hammer_thud";
        [SerializeField] private string enemyHitSfx = "enemy_grunt";

        private Rigidbody2D rb;
        private Collider2D projectileCollider;
        private SpriteRenderer spriteRenderer;
        private Action<HammerProjectile> returnToPool;
        private Collider2D[] ignoredOwnerColliders = Array.Empty<Collider2D>();
        private Vector2 baseVelocity;
        private Vector3 baseScale;
        private float life;
        private float arcVelocity;
        private float spinDirection = 1f;
        private bool bounced;
        private bool pendingReturn;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            projectileCollider = GetComponent<Collider2D>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            baseScale = transform.localScale;
            rb.gravityScale = 0f;
            projectileCollider.isTrigger = true;
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 32;
            }
        }

        private void Update()
        {
            life += Time.deltaTime;
            arcVelocity -= fakeGravity * Time.deltaTime;
            float arc = Mathf.Max(0f, fakeArcHeight + arcVelocity * life - 0.5f * fakeGravity * life * life);
            transform.localScale = baseScale * (1f + arc * 0.25f);
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = Mathf.RoundToInt(arc * 10f) + 50;
            }

            if (life >= maxLifeSeconds && !pendingReturn)
            {
                Despawn();
            }
        }

        /// <summary>
        /// Activates and launches the projectile with the supplied direction and speed.
        /// </summary>
        public void Launch(Vector3 position, Vector2 direction, float speed, Action<HammerProjectile> onReturn, Collider2D[] ownerColliders = null)
        {
            returnToPool = onReturn;
            life = 0f;
            arcVelocity = 1.8f;
            bounced = false;
            pendingReturn = false;
            transform.position = position;
            transform.localScale = baseScale;
            transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            gameObject.SetActive(true);
            SetOwnerCollisionIgnored(ownerColliders, true);
            baseVelocity = direction.normalized * speed;
            spinDirection = direction.x < 0f ? 1f : -1f;
            rb.linearVelocity = baseVelocity;
            rb.angularVelocity = spinDegreesPerSecond * spinDirection;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (((1 << collision.gameObject.layer) & wallLayer.value) == 0)
            {
                return;
            }

            AudioManager.Instance?.Play(wallHitSfx);
            if (!bounced && collision.contactCount > 0)
            {
                bounced = true;
                Vector2 reflected = Vector2.Reflect(rb.linearVelocity.normalized, collision.GetContact(0).normal);
                rb.linearVelocity = reflected * (baseVelocity.magnitude * 0.65f);
                Invoke(nameof(Despawn), 1f);
                return;
            }

            Despawn();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (((1 << other.gameObject.layer) & wallLayer.value) != 0)
            {
                AudioManager.Instance?.Play(wallHitSfx);
                if (!bounced)
                {
                    bounced = true;
                    Vector2 normal = ((Vector2)transform.position - other.ClosestPoint(transform.position)).normalized;
                    if (normal.sqrMagnitude < 0.01f)
                    {
                        normal = -rb.linearVelocity.normalized;
                    }

                    Vector2 reflected = Vector2.Reflect(rb.linearVelocity.normalized, normal);
                    rb.linearVelocity = reflected * (baseVelocity.magnitude * 0.65f);
                    Invoke(nameof(Despawn), 1f);
                    return;
                }

                Despawn();
                return;
            }

            if (other.TryGetComponent(out EnemyHealth enemyHealth))
            {
                enemyHealth.TakeDamage(damage);
                AudioManager.Instance?.Play(enemyHitSfx);
                Despawn();
                return;
            }

            if (other.TryGetComponent(out JamesSaphire boss))
            {
                boss.TakeDamage(damage);
                AudioManager.Instance?.Play(enemyHitSfx);
                Despawn();
            }
        }

        private void Despawn()
        {
            if (pendingReturn)
            {
                return;
            }

            pendingReturn = true;
            CancelInvoke();
            SetOwnerCollisionIgnored(ignoredOwnerColliders, false);
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            returnToPool?.Invoke(this);
        }

        private void SetOwnerCollisionIgnored(Collider2D[] ownerColliders, bool ignored)
        {
            if (projectileCollider == null)
            {
                return;
            }

            ignoredOwnerColliders = ownerColliders ?? Array.Empty<Collider2D>();
            foreach (Collider2D ownerCollider in ignoredOwnerColliders)
            {
                if (ownerCollider != null)
                {
                    Physics2D.IgnoreCollision(projectileCollider, ownerCollider, ignored);
                }
            }
        }
    }
}
