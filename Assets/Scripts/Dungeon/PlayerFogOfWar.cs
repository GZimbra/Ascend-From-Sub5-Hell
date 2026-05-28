using UnityEngine;

namespace Sub5Hell.Dungeon
{
    /// <summary>
    /// Black cave fog overlay that follows the player and leaves a clear reveal radius around them.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class PlayerFogOfWar : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private float revealRadius = 3.2f;
        [SerializeField] private float featherRadius = 2.4f;
        [SerializeField, Range(0f, 1f)] private float maxAlpha = 0.94f;
        [SerializeField] private int sortingOrder = 250;

        private const int TextureSize = 256;
        private const float PixelsPerUnit = 32f;

        private SpriteRenderer spriteRenderer;
        private Texture2D fogTexture;
        private float lastScale;

        public static PlayerFogOfWar Active { get; private set; }

        public static bool IsWorldPositionRevealed(Vector3 worldPosition, float extraRadius = 0f)
        {
            if (Active == null || Active.target == null)
            {
                return true;
            }

            float visibleRadius = Active.revealRadius + Mathf.Max(0f, extraRadius);
            return Vector2.Distance(worldPosition, Active.target.position) <= visibleRadius;
        }

        public void Configure(Transform followTarget, Camera camera, float radius, float feather)
        {
            target = followTarget;
            gameplayCamera = camera;
            revealRadius = radius;
            featherRadius = feather;
        }

        private void Awake()
        {
            Active = this;
            spriteRenderer = GetComponent<SpriteRenderer>();
            fogTexture = CreateFogTexture();
            spriteRenderer.sprite = Sprite.Create(fogTexture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), PixelsPerUnit);
            spriteRenderer.sprite.name = "PlayerFogOfWar";
            spriteRenderer.sprite.hideFlags = HideFlags.HideAndDontSave;
            spriteRenderer.sortingOrder = sortingOrder;
            spriteRenderer.color = Color.white;
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                target = player != null ? player.transform : null;
            }

            if (gameplayCamera == null)
            {
                gameplayCamera = Camera.main;
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            transform.position = new Vector3(target.position.x, target.position.y, 0f);
            ScaleToCamera();
            RebuildFogTextureIfNeeded();
        }

        private void ScaleToCamera()
        {
            if (gameplayCamera == null || !gameplayCamera.orthographic)
            {
                transform.localScale = Vector3.one * 2f;
                return;
            }

            float height = gameplayCamera.orthographicSize * 2f;
            float width = height * gameplayCamera.aspect;
            float spriteWorldSize = TextureSize / PixelsPerUnit;
            float scale = Mathf.Max(width, height) * 1.35f / spriteWorldSize;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private Texture2D CreateFogTexture()
        {
            Texture2D texture = new(TextureSize, TextureSize, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            return texture;
        }

        private void RebuildFogTextureIfNeeded()
        {
            float scale = Mathf.Max(0.001f, transform.localScale.x);
            if (Mathf.Abs(scale - lastScale) < 0.01f)
            {
                return;
            }

            lastScale = scale;
            Vector2 center = new(TextureSize * 0.5f, TextureSize * 0.5f);
            float clearPixels = revealRadius * PixelsPerUnit / scale;
            float featherPixels = Mathf.Max(1f, featherRadius * PixelsPerUnit / scale);

            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.InverseLerp(clearPixels, clearPixels + featherPixels, distance) * maxAlpha;
                    fogTexture.SetPixel(x, y, new Color(0f, 0f, 0f, alpha));
                }
            }

            fogTexture.Apply();
        }
    }
}
