using System;
using Sub5Hell.Player;
using UnityEngine;

namespace Sub5Hell.Boss
{
    /// <summary>
    /// Attach to BossProjectile prefab. Requires Rigidbody2D and Collider2D.
    /// Damages player and returns to pool on impact or timeout.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class BossProjectile : MonoBehaviour
    {
        [SerializeField] private int damage = 15;
        [SerializeField] private float maxLifeSeconds = 4f;
        [SerializeField] private LayerMask wallLayer;

        private Rigidbody2D rb;
        private Action<BossProjectile> returnToPool;
        private float life;
        private bool despawning;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            GetComponent<Collider2D>().isTrigger = true;
            SpriteRenderer renderer = GetComponentInChildren<SpriteRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder = 32;
            }
        }

        private void Update()
        {
            life += Time.deltaTime;
            if (life >= maxLifeSeconds)
            {
                Despawn();
            }
        }

        /// <summary>
        /// Launches the projectile in a normalized direction.
        /// </summary>
        public void Launch(Vector3 position, Vector2 direction, float speed, Action<BossProjectile> onReturn)
        {
            transform.position = position;
            returnToPool = onReturn;
            life = 0f;
            despawning = false;
            gameObject.SetActive(true);
            rb.linearVelocity = direction.normalized * speed;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (((1 << other.gameObject.layer) & wallLayer.value) != 0)
            {
                Despawn();
                return;
            }

            if (other.TryGetComponent(out PlayerHealth playerHealth))
            {
                playerHealth.TakeDamage(damage);
                Despawn();
            }
        }

        private void Despawn()
        {
            if (despawning)
            {
                return;
            }

            despawning = true;
            rb.linearVelocity = Vector2.zero;
            returnToPool?.Invoke(this);
        }
    }
}
