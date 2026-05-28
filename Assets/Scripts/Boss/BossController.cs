using System.Collections;
using Sub5Hell.Player;
using UnityEngine;

namespace Sub5Hell.Boss
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(BossHealth))]
    public sealed class BossController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 1.25f;
        [SerializeField] private float phaseTwoSpeedMultiplier = 1.45f;
        [SerializeField] private float stopDistance = 1.35f;

        [Header("Melee")]
        [SerializeField] private int meleeDamage = 10;
        [SerializeField] private float meleeCooldown = 1f;

        [Header("Brutal Charge")]
        [SerializeField] private float chargeTriggerMinDistance = 3.2f;
        [SerializeField] private float chargeTriggerMaxDistance = 8f;
        [SerializeField] private float chargeWindupSeconds = 1.1f;
        [SerializeField] private float chargeSpeed = 9f;
        [SerializeField] private float chargeDuration = 0.32f;
        [SerializeField] private float chargeCooldown = 4.2f;
        [SerializeField] private int chargeDamage = 22;

        [Header("Fear Scream")]
        [SerializeField] private float screamRadius = 4.4f;
        [SerializeField] private float screamCooldown = 5.5f;
        [SerializeField] private int screamDamage = 9;
        [SerializeField] private float screamSlowSeconds = 1.7f;

        [Header("Shadow Attack")]
        [SerializeField] private float shadowCooldown = 3.8f;
        [SerializeField] private float shadowDelay = 0.8f;
        [SerializeField] private float shadowRadius = 2.3f;
        [SerializeField] private int shadowDamage = 16;

        private Rigidbody2D body;
        private BossHealth health;
        private Transform player;
        private PlayerHealth playerHealth;
        private PlayerController playerController;
        private SpriteRenderer spriteRenderer;
        private bool phaseTwo;
        private bool busy;
        private float nextChargeTime;
        private float nextScreamTime;
        private float nextShadowTime;
        private float nextMeleeTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<BossHealth>();
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            ConfigureBody();
            health.HealthPercentChanged += OnHealthChanged;
        }

        private void OnDestroy()
        {
            if (health != null)
            {
                health.HealthPercentChanged -= OnHealthChanged;
            }
        }

        private void FixedUpdate()
        {
            AcquirePlayerIfNeeded();
            if (busy || player == null || playerHealth == null || !playerHealth.IsAlive || health.IsDead)
            {
                return;
            }

            float distance = Vector2.Distance(body.position, player.position);
            if (TryStartSpecialAttack(distance))
            {
                return;
            }

            if (distance > stopDistance)
            {
                Vector2 direction = ((Vector2)player.position - body.position).normalized;
                body.linearVelocity = direction * CurrentMoveSpeed();
                Face(direction);
                return;
            }

            body.linearVelocity = Vector2.zero;
            TryMeleeAttack();
        }

        public void SetPlayer(Transform target)
        {
            player = target;
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
            playerController = target != null ? target.GetComponent<PlayerController>() : null;
        }

        private bool TryStartSpecialAttack(float distance)
        {
            if (distance >= chargeTriggerMinDistance && distance <= chargeTriggerMaxDistance && Time.time >= nextChargeTime)
            {
                StartCoroutine(ChargeRoutine());
                return true;
            }

            if (distance <= screamRadius && Time.time >= nextScreamTime)
            {
                StartCoroutine(ScreamRoutine());
                return true;
            }

            if (Time.time >= nextShadowTime)
            {
                SpawnShadowAttack();
                nextShadowTime = Time.time + ScaledCooldown(shadowCooldown);
            }

            return false;
        }

        private IEnumerator ChargeRoutine()
        {
            busy = true;
            body.linearVelocity = Vector2.zero;
            SetTint(new Color(0.45f, 0f, 0f, 1f));
            yield return new WaitForSeconds(phaseTwo ? chargeWindupSeconds * 0.65f : chargeWindupSeconds);

            Vector2 direction = player != null ? ((Vector2)player.position - body.position).normalized : Vector2.right;
            Face(direction);
            float endTime = Time.time + chargeDuration;
            bool hitPlayer = false;
            while (Time.time < endTime)
            {
                body.linearVelocity = direction * (phaseTwo ? chargeSpeed * 1.25f : chargeSpeed);
                if (!hitPlayer && playerHealth != null && Vector2.Distance(body.position, player.position) <= 1.25f)
                {
                    hitPlayer = true;
                    playerHealth.TakeDamage(chargeDamage);
                }

                yield return new WaitForFixedUpdate();
            }

            body.linearVelocity = Vector2.zero;
            SetTint(phaseTwo ? new Color(1f, 0.35f, 0.35f, 1f) : Color.white);
            nextChargeTime = Time.time + ScaledCooldown(chargeCooldown);
            busy = false;
        }

        private IEnumerator ScreamRoutine()
        {
            busy = true;
            body.linearVelocity = Vector2.zero;
            SpawnScreamVisual();
            if (playerHealth != null && Vector2.Distance(body.position, player.position) <= screamRadius)
            {
                playerHealth.TakeDamage(screamDamage);
                playerController?.ApplySpeedMultiplier(0.45f, screamSlowSeconds);
            }

            yield return new WaitForSeconds(0.45f);
            nextScreamTime = Time.time + ScaledCooldown(screamCooldown);
            busy = false;
        }

        private void SpawnShadowAttack()
        {
            if (player == null)
            {
                return;
            }

            Vector2 center = (Vector2)player.position + Random.insideUnitCircle * (phaseTwo ? 1.4f : 2.2f);
            GameObject zoneObject = new("BossShadowAttackZone");
            zoneObject.transform.position = center;
            BossAttackZone zone = zoneObject.AddComponent<BossAttackZone>();
            zone.Configure(phaseTwo ? shadowDelay * 0.65f : shadowDelay, phaseTwo ? shadowRadius * 1.12f : shadowRadius, shadowDamage);
        }

        private void TryMeleeAttack()
        {
            if (Time.time < nextMeleeTime || playerHealth == null)
            {
                return;
            }

            float cooldown = phaseTwo ? meleeCooldown * 0.7f : meleeCooldown;
            nextMeleeTime = Time.time + cooldown;
            int damage = phaseTwo ? Mathf.RoundToInt(meleeDamage * 1.35f) : meleeDamage;
            playerHealth.TakeDamage(damage);
        }

        private void SpawnScreamVisual()
        {
            GameObject ring = new("BossFearScream");
            ring.transform.position = transform.position;
            SpriteRenderer renderer = ring.AddComponent<SpriteRenderer>();
            renderer.sprite = CreateRingSprite();
            renderer.color = new Color(0.8f, 0f, 0f, 0.45f);
            renderer.sortingOrder = 18;
            ring.transform.localScale = Vector3.one * screamRadius;
            Destroy(ring, 0.45f);
        }

        private void OnHealthChanged(float percent)
        {
            if (phaseTwo || percent > 0.5f)
            {
                return;
            }

            phaseTwo = true;
            SetTint(new Color(1f, 0.35f, 0.35f, 1f));
        }

        private void AcquirePlayerIfNeeded()
        {
            if (player != null && playerHealth != null)
            {
                return;
            }

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null)
            {
                SetPlayer(playerObject.transform);
            }
        }

        private float CurrentMoveSpeed()
        {
            return phaseTwo ? moveSpeed * phaseTwoSpeedMultiplier : moveSpeed;
        }

        private float ScaledCooldown(float cooldown)
        {
            return phaseTwo ? cooldown * 0.62f : cooldown;
        }

        private void ConfigureBody()
        {
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void Face(Vector2 direction)
        {
            if (direction.sqrMagnitude < 0.01f)
            {
                return;
            }

            Vector3 scale = transform.localScale;
            scale.x = Mathf.Abs(scale.x) * (direction.x < 0f ? -1f : 1f);
            transform.localScale = scale;
        }

        private void SetTint(Color color)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
            }
        }

        private static Sprite CreateRingSprite()
        {
            const int size = 64;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            Vector2 center = new(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = d > 23f && d < 31f ? 1f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
