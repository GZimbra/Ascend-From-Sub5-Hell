using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sub5Hell.Core
{
    /// <summary>
    /// Attach to UI buttons or scene bootstrap objects that need explicit scene loading.
    /// </summary>
    public sealed class SceneLoader : MonoBehaviour
    {
        [SerializeField] private CanvasGroup loadingOverlay;
        [SerializeField] private float fadeDuration = 0.2f;

        /// <summary>
        /// Loads a scene by name using a short fade if a loading overlay is assigned.
        /// </summary>
        public void LoadScene(string sceneName)
        {
            StartCoroutine(LoadRoutine(sceneName));
        }

        /// <summary>
        /// Loads the configured run through GameManager.
        /// </summary>
        public void StartGame()
        {
            GameManager.Instance?.StartNewRun();
        }

        /// <summary>
        /// Restarts the current run through GameManager.
        /// </summary>
        public void Retry()
        {
            GameManager.Instance?.RetryRun();
        }

        /// <summary>
        /// Quits the application or stops play mode inside the Unity editor.
        /// </summary>
        public void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private IEnumerator LoadRoutine(string sceneName)
        {
            yield return Fade(1f);
            yield return SceneManager.LoadSceneAsync(sceneName);
            yield return Fade(0f);
        }

        private IEnumerator Fade(float target)
        {
            if (loadingOverlay == null)
            {
                yield break;
            }

            float start = loadingOverlay.alpha;
            float elapsed = 0f;
            while (elapsed < fadeDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                loadingOverlay.alpha = Mathf.Lerp(start, target, elapsed / fadeDuration);
                yield return null;
            }

            loadingOverlay.alpha = target;
        }
    }
}
