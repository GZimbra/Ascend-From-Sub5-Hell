using Sub5Hell.Player;
using Sub5Hell.Dungeon;
using UnityEngine;

namespace Sub5Hell.Enemy
{
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(EnemyHealth))]
    public abstract class EnemyBase : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] protected float detectionRange = 12f;
        [SerializeField] protected float stopDistance = 1.05f;

        [Header("Movement")]
        [SerializeField] protected float moveSpeed = 2.1f;

        [Header("Attack")]
        [SerializeField] protected int contactDamage = 10;
        [SerializeField] protected float attackRange = 1.15f;
        [SerializeField] protected float attackCooldown = 0.85f;

        [Header("Fog Visibility")]
        [SerializeField] private float fogRevealPadding = 0.25f;

        protected Rigidbody2D body;
        protected Transform player;
        protected PlayerHealth playerHealth;
        protected EnemyHealth health;
        protected float nextAttackTime;

        private SpriteRenderer[] renderers;

        protected virtual void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<EnemyHealth>();
            renderers = GetComponentsInChildren<SpriteRenderer>(true);
            ConfigureBody();
        }

        protected virtual void OnEnable()
        {
            AcquirePlayerIfNeeded();
        }

        protected virtual void FixedUpdate()
        {
            AcquirePlayerIfNeeded();
            if (player == null || playerHealth == null || !playerHealth.IsAlive)
            {
                Stop();
                return;
            }

            TickBehavior(Vector2.Distance(body.position, player.position));
        }

        protected virtual void LateUpdate()
        {
            bool visible = PlayerFogOfWar.IsWorldPositionRevealed(transform.position, fogRevealPadding);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].enabled = visible;
                }
            }
        }

        public void SetPlayer(Transform target)
        {
            player = target;
            playerHealth = target != null ? target.GetComponent<PlayerHealth>() : null;
        }

        protected abstract void TickBehavior(float distanceToPlayer);

        protected bool CanDetect(float distanceToPlayer)
        {
            return distanceToPlayer <= detectionRange;
        }

        protected void Chase(float speed)
        {
            Vector2 direction = ((Vector2)player.position - body.position).normalized;
            body.linearVelocity = direction * speed;
            Face(direction);
        }

        protected void Stop()
        {
            body.linearVelocity = Vector2.zero;
        }

        protected bool TryDamagePlayer()
        {
            if (playerHealth == null || Time.time < nextAttackTime)
            {
                return false;
            }

            if (Vector2.Distance(body.position, player.position) > attackRange)
            {
                return false;
            }

            nextAttackTime = Time.time + attackCooldown;
            playerHealth.TakeDamage(contactDamage);
            return true;
        }

        private void AcquirePlayerIfNeeded()
        {
            if (player != null && playerHealth != null)
            {
                return;
            }

            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject == null)
            {
                return;
            }

            SetPlayer(playerObject.transform);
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
    }
}
