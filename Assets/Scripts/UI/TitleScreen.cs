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
        private const string MenuMusicResource = "Audio/menu";
        private const string ButtonClickResource = "Audio/button_click";
        private const float ButtonClickVolume = 0.75f;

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
        private AudioClip buttonClickClip;

        private void Awake()
        {
            EnsureMenuMusic();
            buttonClickClip = Resources.Load<AudioClip>(ButtonClickResource);
        }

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
            PlayButtonClickSound();
            StartCoroutine(StartGameRoutine());
        }

        private IEnumerator StartGameRoutine()
        {
            yield return new WaitForSecondsRealtime(0.08f);

            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartNewRun();
                yield break;
            }

            SceneManager.LoadScene(gameSceneName);
        }

        private void PlayButtonClickSound()
        {
            if (buttonClickClip == null)
            {
                return;
            }

            GameObject audioObject = new("MenuButtonClickOneShot");
            DontDestroyOnLoad(audioObject);
            AudioSource source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.PlayOneShot(buttonClickClip, ButtonClickVolume);
            Destroy(audioObject, buttonClickClip.length + 0.1f);
        }

        public void QuitGame()
        {
            PlayButtonClickSound();
            StartCoroutine(QuitGameRoutine());
        }

        private IEnumerator QuitGameRoutine()
        {
            yield return new WaitForSecondsRealtime(0.08f);

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void EnsureMenuMusic()
        {
            AudioClip menuMusic = Resources.Load<AudioClip>(MenuMusicResource);
            if (menuMusic == null)
            {
                return;
            }

            if (FindAnyObjectByType<AudioListener>() == null)
            {
                gameObject.AddComponent<AudioListener>();
            }

            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.clip = menuMusic;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0.45f;
            source.Play();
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
