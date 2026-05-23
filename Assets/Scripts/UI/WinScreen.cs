using Sub5Hell.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Sub5Hell.UI
{
    /// <summary>
    /// Attach to the Win Screen Canvas root. Shows completion time and diamond particle rain on WIN.
    /// </summary>
    public sealed class WinScreen : MonoBehaviour
    {
        [SerializeField] private CanvasGroup root;
        [SerializeField] private Graphic completionTimeLabel;
        [SerializeField] private ParticleSystem diamondRain;
        [SerializeField] private Button titleButton;
        [SerializeField] private string completionPrefix = "JAMES SAPHIRE DELETADO.";

        private void OnEnable()
        {
            GameManager.StateChanged += OnStateChanged;
            if (titleButton != null)
            {
                titleButton.onClick.AddListener(ReturnToTitle);
            }
        }

        private void OnDisable()
        {
            GameManager.StateChanged -= OnStateChanged;
            if (titleButton != null)
            {
                titleButton.onClick.RemoveListener(ReturnToTitle);
            }
        }

        /// <summary>
        /// Returns to the title scene.
        /// </summary>
        public void ReturnToTitle()
        {
            GameManager.Instance?.ReturnToTitle();
        }

        private void OnStateChanged(GameState previous, GameState next)
        {
            bool visible = next == GameState.WIN;
            SetVisible(visible);
            if (!visible)
            {
                return;
            }

            float time = GameManager.Instance != null ? GameManager.Instance.RunTimer : 0f;
            SetText(completionTimeLabel, $"{completionPrefix}\nTIME: {FormatTime(time)}");
            diamondRain?.Play();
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
            int ms = Mathf.FloorToInt((seconds - Mathf.Floor(seconds)) * 100f);
            return $"{min:00}:{sec:00}.{ms:00}";
        }

        private static void SetText(Graphic textGraphic, string value)
        {
            System.Reflection.PropertyInfo property = textGraphic?.GetType().GetProperty("text");
            property?.SetValue(textGraphic, value);
        }
    }
}
