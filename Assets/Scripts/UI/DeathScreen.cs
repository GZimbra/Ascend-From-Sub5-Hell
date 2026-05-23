using Sub5Hell.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sub5Hell.UI
{
    /// <summary>
    /// Attach to the Death Screen Canvas root. Shows on DEAD state and retries the run.
    /// </summary>
    public sealed class DeathScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup root;
        [SerializeField] private Graphic bestTimeLabel;
        [SerializeField] private Button retryButton;

        private void OnEnable()
        {
            GameManager.StateChanged += OnStateChanged;
            if (retryButton != null)
            {
                retryButton.onClick.AddListener(Retry);
            }
        }

        private void OnDisable()
        {
            GameManager.StateChanged -= OnStateChanged;
            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(Retry);
            }
        }

        /// <summary>
        /// Retries the run through GameManager.
        /// </summary>
        public void Retry()
        {
            GameManager.Instance?.RetryRun();
        }

        private void OnStateChanged(GameState previous, GameState next)
        {
            SetVisible(next == GameState.DEAD);
            if (next == GameState.DEAD)
            {
                float best = GameManager.Instance != null ? GameManager.Instance.GetBestTime() : -1f;
                SetText(bestTimeLabel, best > 0f ? $"BEST: {FormatTime(best)}" : "BEST: --:--");
            }
        }

        private void SetVisible(bool visible)
        {
            if (root == null)
            {
                gameObject.SetActive(visible);
                return;
            }

            root.alpha = visible ? 1f : 0f;
            root.blocksRaycasts = visible;
            root.interactable = visible;
        }

        private static string FormatTime(float seconds)
        {
            int min = Mathf.FloorToInt(seconds / 60f);
            int sec = Mathf.FloorToInt(seconds % 60f);
            return $"{min:00}:{sec:00}";
        }

        private static void SetText(Graphic textGraphic, string value)
        {
            System.Reflection.PropertyInfo property = textGraphic?.GetType().GetProperty("text");
            property?.SetValue(textGraphic, value);
        }
    }
}
