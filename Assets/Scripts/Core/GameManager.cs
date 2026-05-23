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
        BOSS_FIGHT,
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

        [SerializeField] private string titleSceneName = "TitleScene";
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private bool lockCursorDuringPlay;

        private float runTimer;
        private bool timerRunning;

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
        }

        private void Start()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            if (activeScene.name == gameSceneName && CurrentState == GameState.TITLE)
            {
                runTimer = 0f;
                timerRunning = true;
                SetState(GameState.PLAYING);
                AudioManager.Instance?.PlayMusic();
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
            Cursor.lockState = lockCursorDuringPlay && (nextState == GameState.PLAYING || nextState == GameState.BOSS_FIGHT)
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
        /// Enters the boss-fight state and switches music if an AudioManager exists.
        /// </summary>
        public void BeginBossFight()
        {
            SetState(GameState.BOSS_FIGHT);
            AudioManager.Instance?.PlayBossMusic();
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
            AudioManager.Instance?.PlayMusic();
            SetState(GameState.PLAYING);
        }

        private IEnumerator LoadSceneRoutine(string sceneName, GameState stateAfterLoad)
        {
            SetState(GameState.LOADING);
            yield return SceneManager.LoadSceneAsync(sceneName);
            runTimer = 0f;
            timerRunning = false;
            SetState(stateAfterLoad);
        }
    }
}
