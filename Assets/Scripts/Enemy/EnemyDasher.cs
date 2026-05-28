using UnityEngine;

namespace Sub5Hell.Enemy
{
    public sealed class EnemyDasher : EnemyBase
    {
        [SerializeField] private float dashTriggerDistance = 6f;
        [SerializeField] private float dashSpeed = 8f;
        [SerializeField] private float dashDuration = 0.22f;
        [SerializeField] private float dashCooldown = 1.8f;

        private Vector2 dashDirection;
        private float dashEndsAt;
        private float nextDashTime;
        private bool dashing;

        protected override void TickBehavior(float distanceToPlayer)
        {
            if (dashing)
            {
                body.linearVelocity = dashDirection * dashSpeed;
                TryDamagePlayer();
                if (Time.time >= dashEndsAt)
                {
                    dashing = false;
                    Stop();
                }

                return;
            }

            if (!CanDetect(distanceToPlayer))
            {
                Stop();
                return;
            }

            if (distanceToPlayer <= dashTriggerDistance && Time.time >= nextDashTime)
            {
                StartDash();
                return;
            }

            if (distanceToPlayer > stopDistance)
            {
                Chase(moveSpeed);
                return;
            }

            Stop();
            TryDamagePlayer();
        }

        private void StartDash()
        {
            dashDirection = ((Vector2)player.position - body.position).normalized;
            if (dashDirection.sqrMagnitude < 0.01f)
            {
                dashDirection = Vector2.right;
            }

            dashing = true;
            dashEndsAt = Time.time + dashDuration;
            nextDashTime = Time.time + dashCooldown;
            body.linearVelocity = dashDirection * dashSpeed;
        }
    }
}
