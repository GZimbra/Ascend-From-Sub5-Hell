using System.Collections;
using Sub5Hell.Core;
using Sub5Hell.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Sub5Hell.Items
{
    /// <summary>
    /// Attach to each collectible item prefab. Requires Collider2D configured as trigger.
    /// Applies item-specific effects and registers collection.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class ItemPickup : MonoBehaviour
    {
        [SerializeField] private ItemType itemType;
        [SerializeField] private Light2D auraLight;
        [SerializeField] private Image screenOverlay;
        [SerializeField] private ParticleSystem pickupParticles;
        [SerializeField] private string collectSfx = "item_collect";
        [SerializeField] private Color iceFlash = new(0.25f, 0.7f, 1f, 0.65f);
        [SerializeField] private Color greenFlash = new(0.1f, 1f, 0.3f, 0.55f);
        [SerializeField] private Color amberFlash = new(1f, 0.58f, 0.05f, 0.55f);
        [SerializeField] private float glowRadius = 2.7f;
        [SerializeField] private float glowIntensity = 1.25f;

        private bool collected;
        private SpriteRenderer[] renderers;
        private Collider2D triggerCollider;
        private SpriteRenderer glowRenderer;
        private float glowPhase;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider2D>();
            triggerCollider.isTrigger = true;
            renderers = GetComponentsInChildren<SpriteRenderer>();
            EnsureGlow();
        }

        private void Start()
        {
            if (screenOverlay == null)
            {
                GameObject overlayObject = GameObject.Find("PickupOverlay");
                screenOverlay = overlayObject != null ? overlayObject.GetComponent<Image>() : null;
            }

            if (auraLight != null)
            {
                auraLight.enabled = true;
            }
        }

        private void Update()
        {
            if (collected)
            {
                return;
            }

            glowPhase += Time.deltaTime * 3.2f;
            float pulse = 0.5f + Mathf.Sin(glowPhase) * 0.5f;
            if (auraLight != null)
            {
                auraLight.intensity = glowIntensity + pulse * 0.35f;
            }

            if (glowRenderer != null)
            {
                Color color = GlowColor();
                color.a = 0.30f + pulse * 0.18f;
                glowRenderer.color = color;
                glowRenderer.transform.localScale = Vector3.one * (1.65f + pulse * 0.16f);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (collected || !other.CompareTag("Player"))
            {
                return;
            }

            if (!other.TryGetComponent(out PlayerController playerController) || !other.TryGetComponent(out PlayerHealth playerHealth))
            {
                return;
            }

            collected = true;
            ApplyEffect(playerController, playerHealth);
            ItemCollectionTracker.Instance?.Register(itemType);
            AudioManager.Instance?.Play(collectSfx);
            if (pickupParticles != null)
            {
                ParticleSystem particles = Instantiate(pickupParticles, transform.position, Quaternion.identity);
                particles.Play();
                Destroy(particles.gameObject, particles.main.duration + particles.main.startLifetime.constantMax);
            }

            HideAndDestroy();
        }

        /// <summary>
        /// Applies the pickup effect to the supplied player components.
        /// </summary>
        public void ApplyEffect(PlayerController playerController, PlayerHealth playerHealth)
        {
            switch (itemType)
            {
                case ItemType.PedacoDeGelo:
                    playerController.ApplySpeedMultiplier(0.5f, 2f);
                    StartCoroutine(FlashRoutine(iceFlash, 0.5f));
                    break;
                case ItemType.Gwasha:
                    playerHealth.Heal(20);
                    StartCoroutine(FlashRoutine(greenFlash, 0.35f));
                    break;
                case ItemType.AguaDeCoco:
                    playerController.ApplySpeedMultiplier(1.8f, 5f);
                    StartCoroutine(FlashRoutine(amberFlash, 0.6f));
                    break;
            }
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            if (screenOverlay == null)
            {
                yield break;
            }

            screenOverlay.gameObject.SetActive(true);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float alpha = Mathf.Lerp(color.a, 0f, elapsed / duration);
                screenOverlay.color = new Color(color.r, color.g, color.b, alpha);
                yield return null;
            }

            screenOverlay.color = Color.clear;
            screenOverlay.gameObject.SetActive(false);
        }

        private void HideAndDestroy()
        {
            if (triggerCollider != null)
            {
                triggerCollider.enabled = false;
            }

            foreach (SpriteRenderer spriteRenderer in renderers)
            {
                if (spriteRenderer != null)
                {
                    spriteRenderer.enabled = false;
                }
            }

            Destroy(gameObject, 0.75f);
        }

        private void EnsureGlow()
        {
            Color glowColor = GlowColor();
            if (auraLight == null)
            {
                GameObject lightObject = new("PickupAuraLight");
                lightObject.transform.SetParent(transform, false);
                auraLight = lightObject.AddComponent<Light2D>();
                auraLight.lightType = Light2D.LightType.Point;
                auraLight.color = glowColor;
                auraLight.pointLightOuterRadius = glowRadius;
                auraLight.intensity = glowIntensity;
            }

            if (glowRenderer == null)
            {
                GameObject glowObject = new("PickupGlowSprite");
                glowObject.transform.SetParent(transform, false);
                glowObject.transform.localPosition = Vector3.zero;
                glowRenderer = glowObject.AddComponent<SpriteRenderer>();
                glowRenderer.sprite = CreateGlowSprite();
                glowRenderer.color = glowColor;
                glowRenderer.sortingOrder = 17;
            }
        }

        private Color GlowColor()
        {
            return itemType switch
            {
                ItemType.PedacoDeGelo => new Color(0.30f, 0.78f, 1f, 0.42f),
                ItemType.Gwasha => new Color(0.20f, 1f, 0.42f, 0.42f),
                ItemType.AguaDeCoco => new Color(1f, 0.62f, 0.14f, 0.42f),
                _ => new Color(1f, 0.85f, 0.35f, 0.42f)
            };
        }

        private static Sprite CreateGlowSprite()
        {
            const int size = 48;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            Vector2 center = new(size * 0.5f, size * 0.5f);
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(1f - distance / radius);
                    alpha *= alpha;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = "PickupGlow";
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
