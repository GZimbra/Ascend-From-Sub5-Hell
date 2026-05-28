using System;
using Sub5Hell.Core;
using UnityEngine;

namespace Sub5Hell.Boss
{
    public sealed class BossHealth : MonoBehaviour
    {
        public event Action<float> HealthPercentChanged;
        public event Action Died;

        [SerializeField] private int maxHealth = 45;
        [SerializeField] private float deathEffectLifetime = 3f;

        private int currentHealth;
        private bool dead;

        public float HealthPercent => maxHealth <= 0 ? 0f : currentHealth / (float)maxHealth;
        public bool IsDead => dead;

        private void Awake()
        {
            currentHealth = maxHealth;
        }

        public void TakeDamage(int amount)
        {
            if (dead || amount <= 0)
            {
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - amount);
            HealthPercentChanged?.Invoke(HealthPercent);
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            dead = true;
            SpawnDeathEffect();
            Died?.Invoke();

            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>())
            {
                collider.enabled = false;
            }

            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                renderer.enabled = false;
            }

            GameManager.Instance?.RegisterWin();
            Destroy(gameObject, 0.2f);
        }

        private void SpawnDeathEffect()
        {
            GameObject effect = new("BossDeathEffect");
            effect.transform.position = transform.position;
            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.startColor = new Color(1f, 0f, 0f, 1f);
            main.startLifetime = 0.9f;
            main.startSpeed = 4.6f;
            main.startSize = 0.26f;
            main.duration = 0.45f;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 64) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.55f;

            particles.Play();
            Destroy(effect, deathEffectLifetime);
        }
    }
}
