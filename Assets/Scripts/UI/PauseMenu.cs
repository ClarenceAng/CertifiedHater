using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Pause menu: Resume, Settings, Restart Day, Main Menu, Quit Game (all with confirmations).</summary>
    public class PauseMenu : MonoBehaviour
    {
        public const string ExitMessage = "Are you sure you want to leave? There are still games that need to be reviewed.";

        [SerializeField] GameObject root;
        [SerializeField] Button resumeButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button restartButton;
        [SerializeField] Button mainMenuButton;
        [SerializeField] Button quitButton;
        [SerializeField] SettingsPanel settings;
        [SerializeField] ConfirmDialog confirm;

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            resumeButton.onClick.AddListener(() => GameManager.Instance.Resume());
            settingsButton.onClick.AddListener(() => settings.Open());
            restartButton.onClick.AddListener(() =>
                confirm.Show("Restart the day? Today's progress will be lost.", "Restart", "Cancel", () => GameManager.Instance.RestartDay()));
            mainMenuButton.onClick.AddListener(() =>
                confirm.Show("Return to the main menu? Today's progress will be lost (finished days stay saved).", "Main Menu", "Cancel", () => GameManager.Instance.GoToMainMenu()));
            quitButton.onClick.AddListener(() =>
                confirm.Show(ExitMessage, "Yes", "No", SceneLoader.QuitGame));
            root.SetActive(false);
        }

        public void Show()
        {
            root.SetActive(true);
            AudioManager.PlayUI(SfxId.UIClick);
        }

        public void Hide()
        {
            if (settings.IsOpen) settings.Close();
            root.SetActive(false);
        }

        /// <summary>Escape while paused: close settings first, otherwise resume.</summary>
        public void HandleEscape()
        {
            if (settings.IsOpen) settings.Close();
            else GameManager.Instance.Resume();
        }
    }
}
