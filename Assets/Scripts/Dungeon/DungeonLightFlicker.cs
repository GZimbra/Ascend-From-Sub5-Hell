using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Sub5Hell.Dungeon
{
    /// <summary>
    /// Attach to room Point Light 2D objects. Flickers between random warm intensities.
    /// </summary>
    [RequireComponent(typeof(Light2D))]
    public sealed class DungeonLightFlicker : MonoBehaviour
    {
        [SerializeField] private float minIntensity = 0.6f;
        [SerializeField] private float maxIntensity = 1f;
        [SerializeField] private float minInterval = 0.05f;
        [SerializeField] private float maxInterval = 0.2f;

        private Light2D light2D;
        private Coroutine routine;

        private void Awake()
        {
            light2D = GetComponent<Light2D>();
        }

        private void OnEnable()
        {
            routine = StartCoroutine(FlickerRoutine());
        }

        private void OnDisable()
        {
            if (routine != null)
            {
                StopCoroutine(routine);
            }
        }

        private IEnumerator FlickerRoutine()
        {
            while (true)
            {
                light2D.intensity = Random.Range(minIntensity, maxIntensity);
                yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            }
        }
    }
}
