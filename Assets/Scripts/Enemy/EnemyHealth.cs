using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sub5Hell.Enemy
{
    public sealed class EnemyHealth : MonoBehaviour
    {
        private const string DeathClipResource = "Audio/dead";
        private const float DeathVolume = 0.85f;

        private static readonly Color BloodRed = new(1f, 0f, 0f, 1f);
        private static readonly Color BloodRedFade = new(0.45f, 0f, 0f, 0f);
        private static AudioClip deathClip;

        public event Action<EnemyHealth> Died;

        [SerializeField] private int maxHealth = 3;
        [SerializeField] private float destroyDelay = 0.12f;
        [SerializeField] private float particleLifetime = 2f;

        private int currentHealth;
        private bool dead;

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
            if (currentHealth <= 0)
            {
                Die();
            }
        }

        private void Die()
        {
            dead = true;
            PlayDeathSound(transform.position);
            SpawnDeathParticles();
            Died?.Invoke(this);

            foreach (Collider2D collider in GetComponentsInChildren<Collider2D>())
            {
                collider.enabled = false;
            }

            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>())
            {
                renderer.enabled = false;
            }

            Destroy(gameObject, destroyDelay);
        }

        private static void PlayDeathSound(Vector3 position)
        {
            deathClip ??= Resources.Load<AudioClip>(DeathClipResource);
            if (deathClip == null)
            {
                return;
            }

            GameObject audioObject = new("EnemyDeathOneShot");
            audioObject.transform.position = position;
            AudioSource source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.PlayOneShot(deathClip, DeathVolume);
            Destroy(audioObject, deathClip.length + 0.1f);
        }

        private void SpawnDeathParticles()
        {
            GameObject effect = new("EnemyDeathParticles");
            effect.transform.position = transform.position;
            Light2D deathLight = effect.AddComponent<Light2D>();
            deathLight.lightType = Light2D.LightType.Point;
            deathLight.color = Color.red;
            deathLight.intensity = 2.4f;
            deathLight.pointLightOuterRadius = 2.1f;
            deathLight.pointLightInnerRadius = 0.35f;

            ParticleSystem particles = effect.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.playOnAwake = false;
            main.startColor = BloodRed;
            main.startLifetime = 0.45f;
            main.startSpeed = 3.2f;
            main.startSize = 0.16f;
            main.duration = 0.22f;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(BloodRed, BloodRedFade);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 24) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.22f;

            ParticleSystemRenderer renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.sortingOrder = 30;
            Material deathMaterial = CreateDeathParticleMaterial();
            if (deathMaterial != null)
            {
                renderer.material = deathMaterial;
            }

            particles.Play();
            Destroy(effect, particleLifetime);
        }

        private static Material CreateDeathParticleMaterial()
        {
            Shader shader =
                Shader.Find("Universal Render Pipeline/Particles/Unlit") ??
                Shader.Find("Particles/Standard Unlit") ??
                Shader.Find("Sprites/Default") ??
                Shader.Find("Unlit/Color");

            if (shader == null)
            {
                return null;
            }

            Material material = new(shader);
            SetMaterialColor(material, "_BaseColor", BloodRed);
            SetMaterialColor(material, "_TintColor", BloodRed);
            SetMaterialColor(material, "_Color", BloodRed);
            return material;
        }

        private static void SetMaterialColor(Material material, string propertyName, Color color)
        {
            if (material.HasProperty(propertyName))
            {
                material.SetColor(propertyName, color);
            }
        }
    }
}
