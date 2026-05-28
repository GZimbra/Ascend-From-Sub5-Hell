using UnityEngine;

namespace Sub5Hell.Enemy
{
    public sealed class EnemyRunner : EnemyBase
    {
        [SerializeField] private float sprintDistance = 5f;
        [SerializeField] private float sprintSpeed = 4.2f;

        protected override void TickBehavior(float distanceToPlayer)
        {
            if (!CanDetect(distanceToPlayer))
            {
                Stop();
                return;
            }

            if (distanceToPlayer > stopDistance)
            {
                Chase(distanceToPlayer <= sprintDistance ? sprintSpeed : moveSpeed);
                return;
            }

            Stop();
            TryDamagePlayer();
        }
    }
}
