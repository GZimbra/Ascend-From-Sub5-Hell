using UnityEngine;

namespace Sub5Hell.Dungeon
{
    /// <summary>
    /// Procedural movement feedback for single-sprite entities.
    /// </summary>
    public sealed class EntityMovementAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer targetRenderer;
        [SerializeField] private float bobAmplitude = 0.055f;
        [SerializeField] private float bobFrequency = 8f;
        [SerializeField] private float tiltDegrees = 3.5f;
        [SerializeField] private bool flipByHorizontalMovement = true;

        private Rigidbody2D rb;
        private Vector3 previousPosition;
        private Vector3 baseLocalPosition;
        private Vector3 baseLocalScale;
        private Quaternion baseLocalRotation;
        private float phase;
        private bool initialized;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            targetRenderer ??= GetComponent<SpriteRenderer>();
            if (targetRenderer == null)
            {
                targetRenderer = GetComponentInChildren<SpriteRenderer>();
            }

            previousPosition = transform.position;
            CacheBaseTransform();
        }

        private void OnEnable()
        {
            previousPosition = transform.position;
            CacheBaseTransform();
        }

        private void LateUpdate()
        {
            if (targetRenderer == null)
            {
                return;
            }

            Vector2 deltaVelocity = (Vector2)(transform.position - previousPosition) / Mathf.Max(Time.deltaTime, 0.0001f);
            Vector2 velocity = rb != null && rb.linearVelocity.sqrMagnitude > deltaVelocity.sqrMagnitude
                ? rb.linearVelocity
                : deltaVelocity;

            previousPosition = transform.position;
            float speed = velocity.magnitude;
            if (speed <= 0.03f)
            {
                phase = 0f;
                targetRenderer.transform.localPosition = Vector3.Lerp(targetRenderer.transform.localPosition, baseLocalPosition, Time.deltaTime * 12f);
                targetRenderer.transform.localRotation = Quaternion.Slerp(targetRenderer.transform.localRotation, baseLocalRotation, Time.deltaTime * 12f);
                targetRenderer.transform.localScale = Vector3.Lerp(targetRenderer.transform.localScale, baseLocalScale, Time.deltaTime * 12f);
                return;
            }

            phase += Time.deltaTime * bobFrequency * Mathf.Clamp(speed, 0.75f, 2.4f);
            float wave = Mathf.Sin(phase);
            float squash = 1f + Mathf.Abs(wave) * 0.035f;

            targetRenderer.transform.localPosition = baseLocalPosition + Vector3.up * (Mathf.Abs(wave) * bobAmplitude);
            targetRenderer.transform.localRotation = baseLocalRotation * Quaternion.Euler(0f, 0f, -Mathf.Sign(velocity.x == 0f ? 1f : velocity.x) * tiltDegrees * Mathf.Abs(wave));
            targetRenderer.transform.localScale = new Vector3(baseLocalScale.x / squash, baseLocalScale.y * squash, baseLocalScale.z);

            if (flipByHorizontalMovement && Mathf.Abs(velocity.x) > 0.08f)
            {
                targetRenderer.flipX = velocity.x < 0f;
            }
        }

        public void Configure(float amplitude, float frequency, bool flipHorizontal)
        {
            bobAmplitude = Mathf.Max(0f, amplitude);
            bobFrequency = Mathf.Max(0.1f, frequency);
            flipByHorizontalMovement = flipHorizontal;
        }

        private void CacheBaseTransform()
        {
            if (targetRenderer == null || initialized)
            {
                return;
            }

            baseLocalPosition = targetRenderer.transform.localPosition;
            baseLocalScale = targetRenderer.transform.localScale;
            baseLocalRotation = targetRenderer.transform.localRotation;
            initialized = true;
        }
    }
}
