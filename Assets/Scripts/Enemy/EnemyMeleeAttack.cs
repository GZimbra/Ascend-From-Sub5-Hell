namespace Sub5Hell.Enemy
{
    public sealed class EnemyMeleeAttack : EnemyBase
    {
        protected override void TickBehavior(float distanceToPlayer)
        {
            if (!CanDetect(distanceToPlayer))
            {
                Stop();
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
    }
}
