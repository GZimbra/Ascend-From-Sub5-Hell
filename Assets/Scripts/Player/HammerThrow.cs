using System.Collections;
using System.Collections.Generic;
using Sub5Hell.Boss;
using Sub5Hell.Core;
using Sub5Hell.Enemy;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Sub5Hell.Player
{
    /// <summary>
    /// Attach to the Player prefab. Fires pooled HammerProjectile instances toward the mouse.
    /// </summary>
    public sealed class HammerThrow : MonoBehaviour
    {
        private const string ThrowClipResource = "Audio/throw";

        public System.Action<int, int> AmmoChanged;

        [SerializeField] private HammerProjectile hammerProjectilePrefab;
        [SerializeField] private PlayerController controller;
        [SerializeField] private SpriteRenderer swingRenderer;
        [SerializeField] private float swingRange = 1.45f;
        [SerializeField] private float swingArcDegrees = 115f;
        [SerializeField] private float swingCooldownSeconds = 0.42f;
        [SerializeField] private float swingVisualSeconds = 0.12f;
        [SerializeField] private int swingDamage = 1;
        [SerializeField] private int maxAmmo = 12;
        [SerializeField] private float passiveRefillSeconds = 0.6f;
        [SerializeField] private float fireCooldownSeconds = 0.28f;
        [SerializeField] private float spawnForwardOffset = 0.85f;
        [SerializeField] private float projectileSpeed = 9f;
        [SerializeField] private int poolSize = 18;
        [SerializeField] private LayerMask hitLayerMask = ~0;
        [SerializeField] private string swingSfx = "hammer_swing";
        [SerializeField] private string throwSfx = "hammer_whoosh";
        [SerializeField] private float throwVolume = 0.85f;

        private readonly Queue<HammerProjectile> pool = new();
        private readonly Collider2D[] swingHits = new Collider2D[32];
        private readonly HashSet<int> damagedTargets = new();
        private Collider2D[] ownerColliders;
        private AudioClip throwClip;
        private AudioSource throwSource;
        private int ammo;
        private float nextSwingTime;
        private float nextFireTime;
        private Coroutine refillRoutine;
        private Coroutine swingVisualRoutine;

        public int Ammo => ammo;
        public int MaxAmmo => maxAmmo;

        private void Awake()
        {
            controller ??= GetComponent<PlayerController>();
            ownerColliders = GetComponentsInChildren<Collider2D>();
            ammo = maxAmmo;
            EnsureThrowAudio();
            BuildPool();
        }

        private void OnEnable()
        {
            refillRoutine = StartCoroutine(RefillRoutine());
        }

        private void OnDisable()
        {
            if (refillRoutine != null)
            {
                StopCoroutine(refillRoutine);
            }
        }

        private void Start()
        {
            if (swingRenderer != null)
            {
                swingRenderer.enabled = false;
            }

            AmmoChanged?.Invoke(ammo, maxAmmo);
        }

        private void Update()
        {
            GameState state = GameManager.Instance != null ? GameManager.Instance.CurrentState : GameState.PLAYING;
            if (state != GameState.PLAYING)
            {
                return;
            }

            if (IsAttackHeld())
            {
                TryThrow();
            }
        }

        /// <summary>
        /// Attempts a close-range hammer swing in the current aim direction.
        /// </summary>
        public bool TrySwing()
        {
            if (Time.time < nextSwingTime)
            {
                return false;
            }

            nextSwingTime = Time.time + swingCooldownSeconds;
            Vector2 aimDirection = controller != null ? controller.GetAimDirection() : Vector2.right;
            Vector2 origin = transform.position;
            Vector2 hitCenter = origin + aimDirection * (swingRange * 0.62f);
            damagedTargets.Clear();

            int hitCount = Physics2D.OverlapCircleNonAlloc(hitCenter, swingRange, swingHits, hitLayerMask);
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = swingHits[i];
                if (hit == null || IsOwnerCollider(hit))
                {
                    continue;
                }

                Vector2 toTarget = ((Vector2)hit.bounds.center - origin).normalized;
                if (Vector2.Angle(aimDirection, toTarget) > swingArcDegrees * 0.5f)
                {
                    continue;
                }

                DamageTarget(hit);
            }

            PlaySwingVisual(aimDirection);
            AudioManager.Instance?.Play(swingSfx);
            return true;
        }

        /// <summary>
        /// Attempts to throw a hammer in the current aim direction using ammo.
        /// </summary>
        public bool TryThrow()
        {
            if (ammo <= 0 || hammerProjectilePrefab == null || Time.time < nextFireTime)
            {
                return false;
            }

            nextFireTime = Time.time + fireCooldownSeconds;
            ammo--;
            AmmoChanged?.Invoke(ammo, maxAmmo);
            Vector2 aimDirection = controller != null ? controller.GetAimDirection() : Vector2.right;
            Vector3 spawnPosition = transform.position + (Vector3)(aimDirection * spawnForwardOffset);
            HammerProjectile projectile = GetProjectile();
            projectile.Launch(spawnPosition, aimDirection, projectileSpeed, ReturnProjectile, ownerColliders);
            PlayThrowSound();
            return true;
        }

        private bool IsOwnerCollider(Collider2D candidate)
        {
            if (ownerColliders == null)
            {
                return false;
            }

            foreach (Collider2D ownerCollider in ownerColliders)
            {
                if (candidate == ownerCollider)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsAttackHeld()
        {
#if ENABLE_INPUT_SYSTEM
            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return true;
            }

            if (Gamepad.current != null && Gamepad.current.buttonWest.isPressed)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButton(0);
#else
            return false;
#endif
        }

        private void DamageTarget(Collider2D hit)
        {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy != null)
            {
                int enemyId = enemy.GetInstanceID();
                if (damagedTargets.Add(enemyId))
                {
                    enemy.TakeDamage(swingDamage);
                }

                return;
            }

            BossHealth boss = hit.GetComponentInParent<BossHealth>();
            if (boss == null)
            {
                return;
            }

            int bossId = boss.GetInstanceID();
            if (damagedTargets.Add(bossId))
            {
                boss.TakeDamage(swingDamage);
            }
        }

        private void PlaySwingVisual(Vector2 aimDirection)
        {
            if (swingRenderer == null)
            {
                return;
            }

            if (swingVisualRoutine != null)
            {
                StopCoroutine(swingVisualRoutine);
            }

            swingVisualRoutine = StartCoroutine(SwingVisualRoutine(aimDirection));
        }

        private IEnumerator SwingVisualRoutine(Vector2 aimDirection)
        {
            swingRenderer.enabled = true;
            swingRenderer.transform.localPosition = aimDirection * 0.75f;
            swingRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aimDirection.y, aimDirection.x) * Mathf.Rad2Deg);
            float elapsed = 0f;
            while (elapsed < swingVisualSeconds)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / swingVisualSeconds);
                swingRenderer.color = new Color(1f, 0.9f, 0.45f, Mathf.Lerp(0.85f, 0f, t));
                swingRenderer.transform.localScale = Vector3.one * Mathf.Lerp(0.9f, 1.25f, t);
                yield return null;
            }

            swingRenderer.enabled = false;
        }

        private void BuildPool()
        {
            if (hammerProjectilePrefab == null)
            {
                return;
            }

            for (int i = 0; i < poolSize; i++)
            {
                HammerProjectile projectile = Instantiate(hammerProjectilePrefab);
                projectile.gameObject.SetActive(false);
                pool.Enqueue(projectile);
            }
        }

        private void EnsureThrowAudio()
        {
            throwClip = Resources.Load<AudioClip>(ThrowClipResource);
            if (throwClip == null)
            {
                return;
            }

            throwSource = gameObject.AddComponent<AudioSource>();
            throwSource.playOnAwake = false;
            throwSource.loop = false;
            throwSource.spatialBlend = 0f;
        }

        private void PlayThrowSound()
        {
            if (throwClip != null && throwSource != null)
            {
                throwSource.PlayOneShot(throwClip, throwVolume);
                return;
            }

            AudioManager.Instance?.Play(throwSfx);
        }

        private HammerProjectile GetProjectile()
        {
            if (pool.Count > 0)
            {
                return pool.Dequeue();
            }

            HammerProjectile projectile = Instantiate(hammerProjectilePrefab);
            projectile.gameObject.SetActive(false);
            return projectile;
        }

        private void ReturnProjectile(HammerProjectile projectile)
        {
            projectile.gameObject.SetActive(false);
            pool.Enqueue(projectile);
        }

        private IEnumerator RefillRoutine()
        {
            WaitForSeconds wait = new(passiveRefillSeconds);
            while (true)
            {
                yield return wait;
                if (ammo < maxAmmo)
                {
                    ammo++;
                    AmmoChanged?.Invoke(ammo, maxAmmo);
                }
            }
        }
    }
}
