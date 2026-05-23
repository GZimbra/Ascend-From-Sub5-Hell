using System.Collections;
using Sub5Hell.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Sub5Hell.UI
{
    /// <summary>
    /// Attach to the TitleScene Canvas. Controls title flicker, glitch offsets and menu button behavior.
    /// </summary>
    public sealed class TitleScreen : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private CanvasGroup titleGroup;
        [SerializeField] private RectTransform redGlitchText;
        [SerializeField] private RectTransform cyanGlitchText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button quitButton;
        [SerializeField] private Image buttonGlow;
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private float flickerMinAlpha = 0.55f;
        [SerializeField] private float flickerMaxAlpha = 1f;

        private Coroutine hoverRoutine;

        private void OnEnable()
        {
            StartCoroutine(FlickerRoutine());
            if (startButton != null)
            {
                startButton.onClick.AddListener(StartGame);
            }

            if (quitButton != null)
            {
                quitButton.onClick.AddListener(QuitGame);
            }
        }

        private void OnDisable()
        {
            if (startButton != null)
            {
                startButton.onClick.RemoveListener(StartGame);
            }

            if (quitButton != null)
            {
                quitButton.onClick.RemoveListener(QuitGame);
            }
        }

        /// <summary>
        /// Starts the main game through GameManager.
        /// </summary>
        public void StartGame()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
                return;
            }

            SceneManager.LoadScene(gameSceneName);
        }

        /// <summary>
        /// Closes the game. In the editor, stops Play Mode.
        /// </summary>
        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>
        /// Starts the button hover glow and shake.
        /// </summary>
        public void OnPointerEnter(PointerEventData eventData)
        {
            if (hoverRoutine != null)
            {
                StopCoroutine(hoverRoutine);
            }

            hoverRoutine = StartCoroutine(ButtonHoverRoutine(true));
        }

        /// <summary>
        /// Stops the button hover glow and shake.
        /// </summary>
        public void OnPointerExit(PointerEventData eventData)
        {
            if (hoverRoutine != null)
            {
                StopCoroutine(hoverRoutine);
            }

            hoverRoutine = StartCoroutine(ButtonHoverRoutine(false));
        }

        private IEnumerator FlickerRoutine()
        {
            while (enabled)
            {
                if (titleGroup != null)
                {
                    titleGroup.alpha = Random.Range(flickerMinAlpha, flickerMaxAlpha);
                }

                if (redGlitchText != null)
                {
                    redGlitchText.anchoredPosition = Random.insideUnitCircle * 4f;
                }

                if (cyanGlitchText != null)
                {
                    cyanGlitchText.anchoredPosition = Random.insideUnitCircle * 3f;
                }

                yield return new WaitForSecondsRealtime(Random.Range(0.04f, 0.16f));
            }
        }

        private IEnumerator ButtonHoverRoutine(bool hover)
        {
            float targetAlpha = hover ? 0.8f : 0f;
            float startAlpha = buttonGlow != null ? buttonGlow.color.a : 0f;
            RectTransform rect = startButton != null ? startButton.transform as RectTransform : null;
            Vector2 origin = rect != null ? rect.anchoredPosition : Vector2.zero;
            float elapsed = 0f;
            while (elapsed < 0.18f)
            {
                elapsed += Time.unscaledDeltaTime;
                if (buttonGlow != null)
                {
                    Color c = buttonGlow.color;
                    c.a = Mathf.Lerp(startAlpha, targetAlpha, elapsed / 0.18f);
                    buttonGlow.color = c;
                }

                if (hover && rect != null)
                {
                    rect.anchoredPosition = origin + Random.insideUnitCircle * 2f;
                }

                yield return null;
            }

            if (rect != null)
            {
                rect.anchoredPosition = origin;
            }
        }
    }
}
