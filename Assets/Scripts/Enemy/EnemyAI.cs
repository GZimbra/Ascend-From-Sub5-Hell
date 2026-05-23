using Sub5Hell.Player;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Sub5Hell.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    public sealed class EnemyAI : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private PlayerHealth playerHealth;
        [SerializeField] private float detectionRange = 999f;
        [SerializeField] private float attackRange = 0.75f;
        [SerializeField] private int contactDamage = 15;
        [SerializeField] private float attackCooldown = 0.65f;
        [SerializeField] private float normalSpeed = 2.25f;
        [SerializeField] private float panicSpeed = 3.15f;
        [SerializeField] private float waypointReachedDistance = 0.25f;
        [SerializeField] private float wanderRadius = 2.5f;
        [SerializeField] private float pathRefreshSeconds = 0.22f;
        [SerializeField] private int pathSearchMaxCells = 4096;
        [SerializeField] private float visibleInLightRadius = 3.2f;
        [SerializeField] private float visibilityFadeRadius = 1.2f;
        [SerializeField] private float separationRadius = 0.72f;
        [SerializeField] private float separationWeight = 0.85f;
        [SerializeField] private float wallProbeDistance = 0.35f;
        [SerializeField] private float floorProbeDistance = 0.35f;
        [SerializeField] private LayerMask wallLayer;
        [SerializeField] private Tilemap floorTilemap;

        [Header("Debug")]
        [SerializeField] private bool debugMovement;

        private readonly Collider2D[] separationHits = new Collider2D[12];
        private readonly RaycastHit2D[] wallHits = new RaycastHit2D[4];

        private Rigidbody2D rb;
        private Collider2D bodyCollider;
        private SpriteRenderer[] spriteRenderers;
        private Color[] baseRendererColors;
        private Vector2 desiredVelocity;
        private Vector2 lastValidFloorPosition;
        private Vector2 wanderTarget;
        private float nextAttackTime;
        private float nextPlayerSearchTime;
        private bool hasValidFloorPosition;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();

            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.linearDamping = 0f;
            bodyCollider.isTrigger = false;

            if (wallLayer.value == 0)
            {
                wallLayer = LayerMask.GetMask("Wall");
            }

            ConfigureEntityLayer(gameObject);
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
            baseRendererColors = new Color[spriteRenderers.Length];
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                baseRendererColors[i] = spriteRenderers[i].color;
            }
        }

        private void Start()
        {
            CachePlayer(force: true);
            RememberFloorPosition(rb.position);
            PickWanderTarget();
        }

        private void OnEnable()
        {
            CachePlayer(force: true);
            if (rb != null)
            {
                RememberFloorPosition(rb.position);
            }
        }

        private void OnDisable()
        {
            StopMovement();
        }

        private void FixedUpdate()
        {
            CachePlayer();

            if (player == null)
            {
                Wander();
                return;
            }

            float distance = Vector2.Distance(rb.position, player.position);
            if (distance > detectionRange)
            {
                Wander();
                return;
            }

            if (distance <= attackRange)
            {
                StopMovement();
                TryDamagePlayer(playerHealth);
                return;
            }

            float speed = playerHealth != null && playerHealth.HealthPercent < 0.3f ? panicSpeed : normalSpeed;
            MoveToward(player.position, speed);
        }

        private void LateUpdate()
        {
            KeepInsideFloor();
            UpdateFogVisibility();
        }

        public void SetPlayer(Transform target, PlayerHealth health)
        {
            player = target;
            playerHealth = health != null ? health : target != null ? target.GetComponent<PlayerHealth>() : null;
        }

        public void ConfigureNavigation(Tilemap allowedFloorTilemap)
        {
            floorTilemap = allowedFloorTilemap;
            SnapToNearestFloor();
            RememberFloorPosition(rb != null ? rb.position : (Vector2)transform.position);
            PickWanderTarget();
        }

        private void Wander()
        {
            if (Vector2.Distance(rb.position, wanderTarget) <= waypointReachedDistance || !IsFloorPosition(wanderTarget))
            {
                PickWanderTarget();
            }

            MoveToward(wanderTarget, normalSpeed * 0.65f);
        }

        private void MoveToward(Vector2 target, float speed)
        {
            Vector2 direction = target - rb.position;
            if (direction.sqrMagnitude <= 0.0025f)
            {
                StopMovement();
                return;
            }

            direction.Normalize();
            Vector2 separation = ResolveSeparation();
            if (separation.sqrMagnitude > 0.001f)
            {
                direction = (direction + separation * separationWeight).normalized;
            }

            Vector2 move = ResolveBlockedDirection(direction);
            if (move.sqrMagnitude <= 0.001f)
            {
                StopMovement();
                return;
            }

            desiredVelocity = move.normalized * Mathf.Max(0f, speed);
            Vector2 nextPosition = rb.position + desiredVelocity * Time.fixedDeltaTime;
            rb.MovePosition(nextPosition);
            rb.linearVelocity = desiredVelocity;
            Trace($"target={target} velocity={desiredVelocity}");
        }

        private Vector2 ResolveBlockedDirection(Vector2 direction)
        {
            if (!IsBlocked(direction))
            {
                return direction;
            }

            Vector2 right = new(direction.y, -direction.x);
            Vector2 left = -right;
            bool rightBlocked = IsBlocked(right);
            bool leftBlocked = IsBlocked(left);

            if (!rightBlocked && !leftBlocked)
            {
                Vector2 playerDirection = player != null ? (Vector2)player.position - rb.position : direction;
                return Vector2.Dot(right, playerDirection) >= 0f ? right : left;
            }

            if (!rightBlocked)
            {
                return right;
            }

            return !leftBlocked ? left : Vector2.zero;
        }

        private bool IsBlocked(Vector2 direction)
        {
            if (wallLayer.value == 0 || direction.sqrMagnitude <= 0.001f)
            {
                return false;
            }

            ContactFilter2D filter = new()
            {
                useLayerMask = true,
                layerMask = wallLayer,
                useTriggers = false
            };

            float castDistance = Mathf.Max(0.05f, wallProbeDistance);
            return rb.Cast(direction.normalized, filter, wallHits, castDistance) > 0;
        }

        private Vector2 ResolveSeparation()
        {
            if (separationRadius <= 0f)
            {
                return Vector2.zero;
            }

            int hitCount = Physics2D.OverlapCircleNonAlloc(rb.position, separationRadius, separationHits);
            Vector2 separation = Vector2.zero;
            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = separationHits[i];
                if (hit == null || hit.attachedRigidbody == rb || !hit.TryGetComponent(out EnemyAI other) || other == this)
                {
                    continue;
                }

                Vector2 away = rb.position - (Vector2)hit.transform.position;
                if (away.sqrMagnitude <= 0.0001f)
                {
                    away = Random.insideUnitCircle.normalized;
                }

                separation += away.normalized;
            }

            return separation.sqrMagnitude > 1f ? separation.normalized : separation;
        }

        private void PickWanderTarget()
        {
            Vector2 origin = rb != null ? rb.position : (Vector2)transform.position;
            for (int i = 0; i < 16; i++)
            {
                Vector2 candidate = origin + Random.insideUnitCircle * Mathf.Max(0.5f, wanderRadius);
                if (IsFloorPosition(candidate))
                {
                    wanderTarget = floorTilemap != null ? (Vector2)floorTilemap.GetCellCenterWorld(floorTilemap.WorldToCell(candidate)) : candidate;
                    return;
                }
            }

            wanderTarget = origin;
        }

        private void KeepInsideFloor()
        {
            if (floorTilemap == null)
            {
                return;
            }

            if (IsFloorPosition(transform.position))
            {
                RememberFloorPosition(transform.position);
                return;
            }

            SnapToNearestFloor();
        }

        private void SnapToNearestFloor()
        {
            if (floorTilemap == null)
            {
                return;
            }

            Vector3Int origin = floorTilemap.WorldToCell(transform.position);
            for (int radius = 0; radius <= Mathf.Max(2, Mathf.CeilToInt(floorProbeDistance * 8f)); radius++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    for (int y = -radius; y <= radius; y++)
                    {
                        Vector3Int cell = origin + new Vector3Int(x, y, 0);
                        if (!floorTilemap.HasTile(cell))
                        {
                            continue;
                        }

                        Vector2 floorPosition = floorTilemap.GetCellCenterWorld(cell);
                        transform.position = floorPosition;
                        rb.position = floorPosition;
                        rb.linearVelocity = Vector2.zero;
                        RememberFloorPosition(floorPosition);
                        return;
                    }
                }
            }

            if (hasValidFloorPosition)
            {
                transform.position = lastValidFloorPosition;
                rb.position = lastValidFloorPosition;
                rb.linearVelocity = Vector2.zero;
            }
        }

        private void RememberFloorPosition(Vector2 position)
        {
            if (floorTilemap != null && !IsFloorPosition(position))
            {
                return;
            }

            lastValidFloorPosition = position;
            hasValidFloorPosition = true;
        }

        private bool IsFloorPosition(Vector2 position)
        {
            return floorTilemap == null || floorTilemap.HasTile(floorTilemap.WorldToCell(position));
        }

        private void CachePlayer(bool force = false)
        {
            if (player != null)
            {
                playerHealth ??= player.GetComponent<PlayerHealth>();
                return;
            }

            if (!force && Time.time < nextPlayerSearchTime)
            {
                return;
            }

            nextPlayerSearchTime = Time.time + 1f;
            GameObject found = GameObject.FindGameObjectWithTag("Player");
            if (found != null)
            {
                player = found.transform;
                playerHealth = found.GetComponent<PlayerHealth>();
                return;
            }

            PlayerHealth foundHealth = FindAnyObjectByType<PlayerHealth>();
            if (foundHealth != null)
            {
                player = foundHealth.transform;
                playerHealth = foundHealth;
            }
        }

        private void StopMovement()
        {
            desiredVelocity = Vector2.zero;
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
            }
        }

        private void TryDamagePlayer(PlayerHealth health)
        {
            if (health == null || Time.time < nextAttackTime)
            {
                return;
            }

            nextAttackTime = Time.time + attackCooldown;
            health.TakeDamage(contactDamage);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.gameObject.TryGetComponent(out PlayerHealth health))
            {
                TryDamagePlayer(health);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.TryGetComponent(out PlayerHealth health))
            {
                TryDamagePlayer(health);
            }
        }

        private void UpdateFogVisibility()
        {
            if (player == null || spriteRenderers == null)
            {
                return;
            }

            float distance = Vector2.Distance(transform.position, player.position);
            float alpha = Mathf.InverseLerp(visibleInLightRadius + visibilityFadeRadius, visibleInLightRadius, distance);
            alpha = Mathf.Clamp(alpha, 0.45f, 1f);

            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] == null)
                {
                    continue;
                }

                Color color = i < baseRendererColors.Length ? baseRendererColors[i] : Color.white;
                color.a *= alpha;
                spriteRenderers[i].color = color;
            }
        }

        private void Trace(string message)
        {
            if (debugMovement)
            {
                Debug.Log($"[EnemyAI] {name} | {message}", this);
            }
        }

        private static void ConfigureEntityLayer(GameObject entity)
        {
            int entityLayer = LayerMask.NameToLayer("Entity");
            if (entityLayer < 0)
            {
                return;
            }

            entity.layer = entityLayer;
            Physics2D.IgnoreLayerCollision(entityLayer, entityLayer, true);
        }
    }
}
