using System;
using System.Collections;
using Sub5Hell.Core;
using UnityEngine;

namespace Sub5Hell.Enemy
{
    /// <summary>
    /// Attach to Enemy prefabs. Receives hammer damage and handles death feedback.
    /// </summary>
    public sealed class EnemyHealth : MonoBehaviour
    {
        public event Action<EnemyHealth> Died;

        [SerializeField] private int maxHealth = 2;
        [SerializeField] private ParticleSystem bloodBurstPrefab;
        [SerializeField] private string deathSfx = "enemy_death";
        [SerializeField] private Color damageFlashColor = new(1f, 0.05f, 0.05f, 1f);
        [SerializeField] private float damageFlashSeconds = 0.08f;
        [SerializeField] private Color deathBloodColor = new(0.72f, 0.01f, 0.005f, 1f);
        [SerializeField] private Color deathAshColor = new(0.28f, 0.005f, 0.005f, 1f);

        private int currentHealth;
        private SpriteRenderer[] spriteRenderers;
        private Color[] baseColors;
        private Coroutine flashRoutine;
        private bool dead;

        private void Awake()
        {
            currentHealth = maxHealth;
            spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
            baseColors = new Color[spriteRenderers.Length];
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                baseColors[i] = spriteRenderers[i].color;
            }
        }

        /// <summary>
        /// Applies damage to the enemy and kills it when health reaches zero.
        /// </summary>
        public void TakeDamage(int amount)
        {
            if (dead || amount <= 0)
            {
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - amount);
            FlashDamage();
            if (currentHealth > 0)
            {
                return;
            }

            Die();
        }

        /// <summary>
        /// Resets health for reuse by a pool or respawn system.
        /// </summary>
        public void ResetHealth()
        {
            dead = false;
            currentHealth = maxHealth;
        }

        private void FlashDamage()
        {
            if (flashRoutine != null)
            {
                StopCoroutine(flashRoutine);
            }

            flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            SetRendererColor(damageFlashColor);
            yield return new WaitForSeconds(damageFlashSeconds);
            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                {
                    spriteRenderers[i].color = baseColors[i];
                }
            }
        }

        private void SetRendererColor(Color color)
        {
            foreach (SpriteRenderer spriteRenderer in spriteRenderers)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = color;
                }
            }
        }

        private void Die()
        {
            dead = true;
            AudioManager.Instance?.Play(deathSfx);
            ParticleSystem burst = bloodBurstPrefab != null
                ? Instantiate(bloodBurstPrefab, transform.position, Quaternion.identity)
                : CreateFallbackDeathBurst();
            burst.Play();
            Destroy(burst.gameObject, burst.main.duration + burst.main.startLifetime.constantMax + 0.15f);

            Died?.Invoke(this);
            Destroy(gameObject);
        }

        private ParticleSystem CreateFallbackDeathBurst()
        {
            GameObject burstObject = new("EnemyDeathBurst");
            burstObject.transform.position = transform.position;

            ParticleSystem burst = burstObject.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = burst.main;
            main.duration = 0.32f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.24f, 0.58f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 4.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.18f);
            main.startColor = new ParticleSystem.MinMaxGradient(deathBloodColor, deathAshColor);
            main.gravityModifier = 0.12f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.EmissionModule emission = burst.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[]
            {
                new ParticleSystem.Burst(0f, (short)28),
                new ParticleSystem.Burst(0.05f, (short)10)
            });

            ParticleSystem.ShapeModule shape = burst.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.18f;
            shape.arc = 360f;

            ParticleSystem.ColorOverLifetimeModule color = burst.colorOverLifetime;
            color.enabled = true;
            Gradient gradient = new();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(deathBloodColor, 0f),
                    new GradientColorKey(deathAshColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.75f, 0.45f),
                    new GradientAlphaKey(0f, 1f)
                });
            color.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = burst.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 34;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            return burst;
        }
    }
}
