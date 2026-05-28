using Sub5Hell.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sub5Hell.Boss
{
    public sealed class BossAttackZone : MonoBehaviour
    {
        [SerializeField] private float armDelay = 0.85f;
        [SerializeField] private float activeSeconds = 0.28f;
        [SerializeField] private int damage = 14;
        [SerializeField] private float radius = 1.25f;
        [SerializeField] private Color warningColor = new(1f, 0f, 0.12f, 0.26f);
        [SerializeField] private Color activeColor = new(1f, 0f, 0.03f, 0.82f);
        [SerializeField] private Color glowColor = new(1f, 0f, 0.08f, 0.42f);

        private SpriteRenderer rendererCache;
        private SpriteRenderer glowRenderer;
        private Light2D neonLight;
        private float createdAt;
        private bool triggered;

        private void Awake()
        {
            Sprite circle = CreateCircleSprite();
            glowRenderer = gameObject.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = circle;
            glowRenderer.color = glowColor;
            glowRenderer.sortingOrder = 15;

            rendererCache = gameObject.AddComponent<SpriteRenderer>();
            rendererCache.sprite = circle;
            rendererCache.color = warningColor;
            rendererCache.sortingOrder = 16;

            neonLight = gameObject.AddComponent<Light2D>();
            neonLight.lightType = Light2D.LightType.Point;
            neonLight.color = Color.red;
            neonLight.intensity = 1.25f;
            neonLight.pointLightOuterRadius = radius * 1.6f;
            neonLight.pointLightInnerRadius = radius * 0.35f;

            transform.localScale = Vector3.one * radius;
            createdAt = Time.time;
        }

        private void Update()
        {
            float elapsed = Time.time - createdAt;
            if (!triggered && elapsed >= armDelay)
            {
                triggered = true;
                rendererCache.color = activeColor;
                glowRenderer.color = new Color(1f, 0f, 0.03f, 0.62f);
                if (neonLight != null)
                {
                    neonLight.intensity = 2.8f;
                    neonLight.pointLightOuterRadius = radius * 2.2f;
                }

                DamagePlayer();
            }

            if (elapsed >= armDelay + activeSeconds)
            {
                Destroy(gameObject);
            }
        }

        public void Configure(float delay, float zoneRadius, int zoneDamage)
        {
            armDelay = delay;
            radius = zoneRadius;
            damage = zoneDamage;
            transform.localScale = Vector3.one * radius;
            if (neonLight != null)
            {
                neonLight.pointLightOuterRadius = radius * 1.6f;
                neonLight.pointLightInnerRadius = radius * 0.35f;
            }
        }

        private void DamagePlayer()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, radius * 0.5f);
            foreach (Collider2D hit in hits)
            {
                PlayerHealth playerHealth = hit.GetComponentInParent<PlayerHealth>();
                if (playerHealth != null)
                {
                    playerHealth.TakeDamage(damage);
                    return;
                }
            }
        }

        private static Sprite CreateCircleSprite()
        {
            const int size = 48;
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            Vector2 center = new(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = distance <= size * 0.48f ? 1f : 0f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }
    }
}
