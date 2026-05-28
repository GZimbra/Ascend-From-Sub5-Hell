using System;
using System.Collections;
using Sub5Hell.Core;
using UnityEngine;

namespace Sub5Hell.Player
{
    /// <summary>
    /// Attach to the Player prefab. Owns HP, damage immunity, healing and hit feedback events.
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        public event Action<int, int> HealthChanged;
        public event Action Damaged;
        public event Action Died;

        [SerializeField] private int maxHealth = 100;
        [SerializeField] private float invulnerabilitySeconds = 0.6f;
        [SerializeField] private string hitSfx = "player_hit";
        [SerializeField] private string deathSfx = "player_death";
        [SerializeField] private Color damageFlashColor = new(1f, 0.05f, 0.05f, 1f);
        [SerializeField] private float damageFlashSeconds = 0.12f;

        private int currentHealth;
        private SpriteRenderer[] spriteRenderers;
        private Color[] baseColors;
        private Coroutine flashRoutine;
        private bool invulnerable;

        public int CurrentHealth => currentHealth;
        public int MaxHealth => maxHealth;
        public float HealthPercent => maxHealth <= 0 ? 0f : currentHealth / (float)maxHealth;
        public bool IsAlive => currentHealth > 0;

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

        private void Start()
        {
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        /// <summary>
        /// Applies damage if the player is alive and not in the invulnerability window.
        /// </summary>
        public void TakeDamage(int amount)
        {
            if (amount <= 0 || currentHealth <= 0 || invulnerable)
            {
                return;
            }

            currentHealth = Mathf.Max(0, currentHealth - amount);
            HealthChanged?.Invoke(currentHealth, maxHealth);
            Damaged?.Invoke();
            FlashDamage();
            AudioManager.Instance?.Play(hitSfx);

            if (currentHealth <= 0)
            {
                AudioManager.Instance?.Play(deathSfx);
                Died?.Invoke();
                GameManager.Instance?.RegisterDeath();
                return;
            }

            StartCoroutine(InvulnerabilityRoutine());
        }

        /// <summary>
        /// Restores health up to MaxHealth.
        /// </summary>
        public void Heal(int amount)
        {
            if (amount <= 0 || currentHealth <= 0)
            {
                return;
            }

            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            HealthChanged?.Invoke(currentHealth, maxHealth);
        }

        private IEnumerator InvulnerabilityRoutine()
        {
            invulnerable = true;
            yield return new WaitForSeconds(invulnerabilitySeconds);
            invulnerable = false;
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
            foreach (SpriteRenderer spriteRenderer in spriteRenderers)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.color = damageFlashColor;
                }
            }

            yield return new WaitForSeconds(damageFlashSeconds);

            for (int i = 0; i < spriteRenderers.Length; i++)
            {
                if (spriteRenderers[i] != null)
                {
                    spriteRenderers[i].color = baseColors[i];
                }
            }
        }
    }
}
