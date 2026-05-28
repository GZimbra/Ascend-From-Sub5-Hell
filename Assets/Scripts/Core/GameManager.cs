using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sub5Hell.Core
{
    /// <summary>
    /// High-level runtime states used by the game flow.
    /// </summary>
    public enum GameState
    {
        TITLE,
        LOADING,
        PLAYING,
        PAUSED,
        DEAD,
        WIN
    }

    /// <summary>
    /// Attach to a persistent empty GameObject named "GameManager" in TitleScene.
    /// Controls global state, scene transitions, timer and run persistence.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public static event Action<GameState, GameState> StateChanged;
        public static event Action<float> TimerChanged;

        private const string BestTimeKey = "SUB5HELL_BEST_TIME";
        private const string LastTimeKey = "SUB5HELL_LAST_TIME";
        private const string AmbientClipResource = "Audio/ambient";
        private const string IntroClipResource = "Audio/intro";
        private const string WinClipResource = "Audio/win";

        [SerializeField] private string titleSceneName = "TitleScene";
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private bool lockCursorDuringPlay;
        [SerializeField] private float ambientVolume = 0.45f;
        [SerializeField] private float introVolume = 0.9f;
        [SerializeField] private float winVolume = 0.9f;

        private float runTimer;
        private bool timerRunning;
        private AudioClip ambientClip;
        private AudioSource ambientSource;
        private AudioClip introClip;
        private AudioSource introSource;
        private AudioClip winClip;
        private AudioSource winSource;
        private AudioListener fallbackAudioListener;

        public GameState CurrentState { get; private set; } = GameState.TITLE;
        public float RunTimer => runTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureAmbientAudio();
            EnsureIntroAudio();
            EnsureWinAudio();
            EnsureAudioListener();
        }

        private void Start()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name == gameSceneName && CurrentState == GameState.TITLE)
            {
                runTimer = 0f;
                timerRunning = true;
                EnsureAudioListener();
                SetState(GameState.PLAYING);
                AudioManager.Instance?.PlayMusic();
                PlayAmbientMusic();
                PlayIntroSound();
            }
        }

        private void Update()
        {
            if (!timerRunning)
            {
                return;
            }

            runTimer += Time.unscaledDeltaTime;
            TimerChanged?.Invoke(runTimer);
        }

        /// <summary>
        /// Changes the game state and emits a state transition event.
        /// </summary>
        public void SetState(GameState nextState)
        {
            if (CurrentState == nextState)
            {
                return;
            }

            GameState previous = CurrentState;
            CurrentState = nextState;

            Time.timeScale = nextState == GameState.PAUSED ? 0f : 1f;
            Cursor.lockState = lockCursorDuringPlay && nextState == GameState.PLAYING
                ? CursorLockMode.Confined
                : CursorLockMode.None;

            StateChanged?.Invoke(previous, nextState);
        }

        /// <summary>
        /// Loads the main gameplay scene and starts a fresh run timer.
        /// </summary>
        public void StartNewRun()
        {
            StartCoroutine(LoadAndStartRoutine());
        }

        /// <summary>
        /// Returns to the title scene and resets transient runtime state.
        /// </summary>
        public void ReturnToTitle()
        {
            StartCoroutine(LoadSceneRoutine(titleSceneName, GameState.TITLE));
        }

        /// <summary>
        /// Restarts the gameplay scene after death.
        /// </summary>
        public void RetryRun()
        {
            StartNewRun();
        }

        /// <summary>
        /// Records a death, stops the timer and saves the last run time.
        /// </summary>
        public void RegisterDeath()
        {
            timerRunning = false;
            PlayerPrefs.SetFloat(LastTimeKey, runTimer);
            PlayerPrefs.Save();
            SetState(GameState.DEAD);
        }

        /// <summary>
        /// Records a win, stores best time if improved and transitions to WIN.
        /// </summary>
        public void RegisterWin()
        {
            timerRunning = false;
            float best = PlayerPrefs.GetFloat(BestTimeKey, float.MaxValue);
            if (runTimer < best)
            {
                PlayerPrefs.SetFloat(BestTimeKey, runTimer);
            }

            PlayerPrefs.SetFloat(LastTimeKey, runTimer);
            PlayerPrefs.Save();
            PlayWinSound();
            SetState(GameState.WIN);
        }

        /// <summary>
        /// Returns the best stored completion time, or -1 when no win was recorded.
        /// </summary>
        public float GetBestTime()
        {
            return PlayerPrefs.HasKey(BestTimeKey) ? PlayerPrefs.GetFloat(BestTimeKey) : -1f;
        }

        /// <summary>
        /// Returns the last stored run time, or -1 when none exists.
        /// </summary>
        public float GetLastTime()
        {
            return PlayerPrefs.HasKey(LastTimeKey) ? PlayerPrefs.GetFloat(LastTimeKey) : -1f;
        }

        private IEnumerator LoadAndStartRoutine()
        {
            SetState(GameState.LOADING);
            yield return SceneManager.LoadSceneAsync(gameSceneName);
            runTimer = 0f;
            timerRunning = true;
            EnsureAudioListener();
            AudioManager.Instance?.PlayMusic();
            PlayAmbientMusic();
            SetState(GameState.PLAYING);
            PlayIntroSound();
        }

        private IEnumerator LoadSceneRoutine(string sceneName, GameState stateAfterLoad)
        {
            SetState(GameState.LOADING);
            yield return SceneManager.LoadSceneAsync(sceneName);
            runTimer = 0f;
            timerRunning = false;
            StopAmbientMusic();
            SetState(stateAfterLoad);
        }

        private void EnsureAmbientAudio()
        {
            ambientClip = Resources.Load<AudioClip>(AmbientClipResource);
            if (ambientClip == null)
            {
                return;
            }

            ambientSource = gameObject.AddComponent<AudioSource>();
            ambientSource.clip = ambientClip;
            ambientSource.playOnAwake = false;
            ambientSource.loop = true;
            ambientSource.spatialBlend = 0f;
            ambientSource.volume = ambientVolume;
        }

        private void PlayAmbientMusic()
        {
            if (ambientSource == null || ambientClip == null)
            {
                return;
            }

            ambientSource.volume = ambientVolume;
            if (!ambientSource.isPlaying)
            {
                ambientSource.Play();
            }
        }

        private void StopAmbientMusic()
        {
            if (ambientSource != null && ambientSource.isPlaying)
            {
                ambientSource.Stop();
            }
        }

        private void EnsureIntroAudio()
        {
            introClip = Resources.Load<AudioClip>(IntroClipResource);
            if (introClip == null)
            {
                return;
            }

            introSource = gameObject.AddComponent<AudioSource>();
            introSource.playOnAwake = false;
            introSource.loop = false;
            introSource.spatialBlend = 0f;
        }

        private void PlayIntroSound()
        {
            if (introClip == null || introSource == null)
            {
                return;
            }

            introSource.Stop();
            introSource.PlayOneShot(introClip, introVolume);
        }

        private void EnsureWinAudio()
        {
            winClip = Resources.Load<AudioClip>(WinClipResource);
            if (winClip == null)
            {
                return;
            }

            winSource = gameObject.AddComponent<AudioSource>();
            winSource.playOnAwake = false;
            winSource.loop = false;
            winSource.spatialBlend = 0f;
        }

        private void PlayWinSound()
        {
            if (winClip == null || winSource == null)
            {
                return;
            }

            winSource.Stop();
            winSource.PlayOneShot(winClip, winVolume);
        }

        private void EnsureAudioListener()
        {
            if (FindAnyObjectByType<AudioListener>() != null)
            {
                return;
            }

            fallbackAudioListener ??= gameObject.AddComponent<AudioListener>();
        }
    }
}
