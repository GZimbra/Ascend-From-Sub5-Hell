using UnityEngine;

namespace Sub5Hell.Core
{
    /// <summary>
    /// Attach to Main Camera in GameScene. Smoothly follows the player while preserving camera Z and tilt.
    /// </summary>
    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothTime;
        [SerializeField] private Vector2 offset;

        private Vector3 velocity;
        private float fixedZ;

        private void Awake()
        {
            fixedZ = transform.position.z;
        }

        private void Start()
        {
            if (target == null)
            {
                GameObject player = GameObject.FindGameObjectWithTag("Player");
                target = player != null ? player.transform : null;
            }

            SnapToTarget();
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desired = new(target.position.x + offset.x, target.position.y + offset.y, fixedZ);
            if (smoothTime <= 0.001f)
            {
                velocity = Vector3.zero;
                transform.position = desired;
                return;
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired, ref velocity, smoothTime);
        }

        /// <summary>
        /// Immediately moves the camera to the target position.
        /// </summary>
        public void SnapToTarget()
        {
            if (target == null)
            {
                return;
            }

            transform.position = new Vector3(target.position.x + offset.x, target.position.y + offset.y, fixedZ);
        }
    }
}
