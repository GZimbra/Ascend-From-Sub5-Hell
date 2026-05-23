using System;
using System.Collections;
using System.Collections.Generic;
using Sub5Hell.Core;
using Sub5Hell.Dungeon;
using Sub5Hell.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Sub5Hell.Boss
{
    /// <summary>
    /// Attach to JamesSaphire boss prefab. Requires Rigidbody2D and Collider2D.
    /// Controls boss activation, HP, phases, projectile bursts, shake and win transition.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class JamesSaphire : MonoBehaviour
    {
        public event Action<int, int> BossHealthChanged;
        public event Action<BossPhase> PhaseChanged;

        [SerializeField] private int maxHealth = 20;
        [SerializeField] private float phaseOneSpeed = 2f;
        [SerializeField] private float phaseTwoSpeed = 3.2f;
        [SerializeField] private float projectileSpeed = 5f;
        [SerializeField] private BossProjectile projectilePrefab;
        [SerializeField] private int projectilePoolSize = 32;
        [SerializeField] private Transform player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private Light2D eyeLight;
        [SerializeField] private Image vignetteOverlay;
        [SerializeField] private Image whiteFlashOverlay;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private string deathSfx = "boss_death";
        [SerializeField] private string shootSfx = "boss_shoot";
        [SerializeField] private LayerMask wallLayer;
        [SerializeField] private float wallProbeDistance = 1.1f;
        [SerializeField] private float activationDetectionRange = 13f;

        private readonly Queue<BossProjectile> projectilePool = new();
        private Rigidbody2D rb;
        private RoomData activationRoom;
        private BossPhase phase = BossPhase.Inactive;
        private int health;
        private Coroutine attackRoutine;
        private Coroutine cameraShakeRoutine;
        private Vector3 cameraOrigin;

        public BossPhase Phase => phase;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            if (wallLayer.value == 0)
            {
                wallLayer = LayerMask.GetMask("Wall");
            }

            health = maxHealth;
            gameplayCamera ??= Camera.main;
            vignetteOverlay ??= FindUiImage("BossVignette");
            whiteFlashOverlay ??= FindUiImage("WhiteFlash");
            if (gameplayCamera != null)
            {
                cameraOrigin = gameplayCamera.transform.localPosition;
            }

            BuildProjectilePool();
        }

        private void OnEnable()
        {
            CachePlayer();
        }

        private void OnDisable()
        {
            if (playerHealth != null)
            {
                playerHealth.Damaged -= ShakeCamera;
            }
        }

        private void FixedUpdate()
        {
            CachePlayer();
            if (phase == BossPhase.Inactive)
            {
                ActivateIfPlayerDetected();
                return;
            }

            if (phase == BossPhase.Dead || player == null)
            {
                return;
            }

            float speed = phase == BossPhase.Phase2 ? phaseTwoSpeed : phaseOneSpeed;
            Vector2 direction = ((Vector2)player.position - rb.position).normalized;
            if (direction.sqrMagnitude <= 0.001f)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 moveDirection = ResolveMoveDirection(direction);
            if (moveDirection.sqrMagnitude <= 0.001f)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 velocity = moveDirection.normalized * speed;
            rb.MovePosition(rb.position + velocity * Time.fixedDeltaTime);
            rb.linearVelocity = velocity;
        }

        /// <summary>
        /// Assigns the room that controls boss activation.
        /// </summary>
        public void ConfigureActivationRoom(RoomData room)
        {
            activationRoom = room;
            CachePlayer();
        }

        /// <summary>
        /// Activates the boss fight if it is not already active.
        /// </summary>
        public void Activate()
        {
            if (phase != BossPhase.Inactive)
            {
                return;
            }

            gameObject.SetActive(true);
            CachePlayer();
            SetPhase(BossPhase.Phase1);
            attackRoutine = StartCoroutine(AttackRoutine());
            GameManager.Instance?.BeginBossFight();
        }

        /// <summary>
        /// Applies hammer damage to James Saphire.
        /// </summary>
        public void TakeDamage(int amount)
        {
            if (phase == BossPhase.Inactive || phase == BossPhase.Dead || amount <= 0)
            {
                return;
            }

            health = Mathf.Max(0, health - amount);
            BossHealthChanged?.Invoke(health, maxHealth);

            if (health <= maxHealth / 2 && phase == BossPhase.Phase1)
            {
                SetPhase(BossPhase.Phase2);
            }

            if (health <= 0)
            {
                StartCoroutine(DeathRoutine());
            }
        }

        private void CachePlayer()
        {
            if (player == null)
            {
                GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
                player = playerObject != null ? playerObject.transform : null;
            }

            playerHealth ??= player != null ? player.GetComponent<PlayerHealth>() : null;
            if (playerHealth != null)
            {
                playerHealth.Damaged -= ShakeCamera;
                playerHealth.Damaged += ShakeCamera;
            }
        }

        private void ActivateIfPlayerDetected()
        {
            if (player == null)
            {
                return;
            }

            float distance = Vector2.Distance(transform.position, player.position);
            if (distance > activationDetectionRange)
            {
                rb.linearVelocity = Vector2.zero;
                return;
            }

            bool lineClear = wallLayer.value == 0 || Physics2D.Linecast(rb.position, player.position, wallLayer).collider == null;
            if (lineClear)
            {
                Activate();
            }
        }

        private static Image FindUiImage(string objectName)
        {
            GameObject found = GameObject.Find(objectName);
            return found != null ? found.GetComponent<Image>() : null;
        }

        private void SetPhase(BossPhase nextPhase)
        {
            phase = nextPhase;
            if (eyeLight != null)
            {
                eyeLight.intensity = nextPhase == BossPhase.Phase2 ? 1.7f : 1.1f;
            }

            if (vignetteOverlay != null)
            {
                Color c = vignetteOverlay.color;
                c.a = nextPhase == BossPhase.Phase2 ? 0.7f : 0.4f;
                vignetteOverlay.color = c;
            }

            PhaseChanged?.Invoke(nextPhase);
        }

        private IEnumerator AttackRoutine()
        {
            while (phase != BossPhase.Dead)
            {
                if (phase == BossPhase.Phase1)
                {
                    FireBurst(4, 45f);
                    yield return new WaitForSeconds(2f);
                }
                else if (phase == BossPhase.Phase2)
                {
                    FireBurst(8, 0f);
                    yield return new WaitForSeconds(1.2f);
                }
                else
                {
                    yield return null;
                }
            }
        }

        private void FireBurst(int count, float angleOffset)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = angleOffset + i * (360f / count);
                Vector2 dir = new(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                BossProjectile projectile = GetProjectile();
                projectile.Launch(transform.position, dir, projectileSpeed, ReturnProjectile);
            }

            AudioManager.Instance?.Play(shootSfx);
        }

        private Vector2 ResolveMoveDirection(Vector2 desiredDirection)
        {
            if (wallLayer.value == 0)
            {
                return desiredDirection;
            }

            RaycastHit2D forwardHit = Physics2D.CircleCast(rb.position, 0.58f, desiredDirection, wallProbeDistance, wallLayer);
            if (forwardHit.collider == null)
            {
                return desiredDirection;
            }

            Vector2 right = Vector2.Perpendicular(desiredDirection).normalized;
            Vector2 left = -right;
            bool rightClear = Physics2D.CircleCast(rb.position, 0.54f, right, wallProbeDistance, wallLayer).collider == null;
            bool leftClear = Physics2D.CircleCast(rb.position, 0.54f, left, wallProbeDistance, wallLayer).collider == null;

            if (rightClear)
            {
                return (desiredDirection * 0.25f + right * 0.75f).normalized;
            }

            if (leftClear)
            {
                return (desiredDirection * 0.25f + left * 0.75f).normalized;
            }

            Vector2 slide = Vector2.Perpendicular(forwardHit.normal).normalized;
            return Vector2.Dot(slide, desiredDirection) < 0f ? -slide : slide;
        }

        private void BuildProjectilePool()
        {
            if (projectilePrefab == null)
            {
                return;
            }

            for (int i = 0; i < projectilePoolSize; i++)
            {
                BossProjectile projectile = Instantiate(projectilePrefab);
                projectile.gameObject.SetActive(false);
                projectilePool.Enqueue(projectile);
            }
        }

        private BossProjectile GetProjectile()
        {
            if (projectilePool.Count > 0)
            {
                return projectilePool.Dequeue();
            }

            BossProjectile projectile = Instantiate(projectilePrefab);
            projectile.gameObject.SetActive(false);
            return projectile;
        }

        private void ReturnProjectile(BossProjectile projectile)
        {
            projectile.gameObject.SetActive(false);
            projectilePool.Enqueue(projectile);
        }

        private void ShakeCamera()
        {
            if (gameplayCamera == null)
            {
                return;
            }

            if (cameraShakeRoutine != null)
            {
                StopCoroutine(cameraShakeRoutine);
            }

            cameraShakeRoutine = StartCoroutine(CameraShakeRoutine(0.18f, 0.12f));
        }

        private IEnumerator CameraShakeRoutine(float duration, float amplitude)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                gameplayCamera.transform.localPosition = cameraOrigin + (Vector3)(UnityEngine.Random.insideUnitCircle * amplitude);
                yield return null;
            }

            gameplayCamera.transform.localPosition = cameraOrigin;
        }

        private IEnumerator DeathRoutine()
        {
            if (phase == BossPhase.Dead)
            {
                yield break;
            }

            SetPhase(BossPhase.Dead);
            if (attackRoutine != null)
            {
                StopCoroutine(attackRoutine);
            }

            AudioManager.Instance?.Play(deathSfx);
            Time.timeScale = 0.2f;
            yield return new WaitForSecondsRealtime(1f);
            Time.timeScale = 1f;
            yield return FlashBloodRoutine();
            GameManager.Instance?.RegisterWin();
            gameObject.SetActive(false);
        }

        private IEnumerator FlashBloodRoutine()
        {
            if (whiteFlashOverlay == null)
            {
                yield break;
            }

            whiteFlashOverlay.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < 0.45f)
            {
                elapsed += Time.unscaledDeltaTime;
                whiteFlashOverlay.color = new Color(0.72f, 0.01f, 0.005f, Mathf.Lerp(1f, 0f, elapsed / 0.45f));
                yield return null;
            }

            whiteFlashOverlay.gameObject.SetActive(false);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (phase != BossPhase.Inactive || activationRoom == null || !other.CompareTag("Player"))
            {
                return;
            }

            Activate();
        }
    }
}
