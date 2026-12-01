using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Main menu: Continue, Start Game, Day 6 (once unlocked), Settings, Credits, Exit Game.</summary>
    public class MainMenu : MonoBehaviour
    {
        [SerializeField] CampaignConfig campaign;
        [SerializeField] GameObject mainButtons;
        [SerializeField] Button continueButton;
        [SerializeField] TMP_Text continueLabel;
        [SerializeField] Button startButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button creditsButton;
        [SerializeField] Button exitButton;
        [SerializeField] GameObject creditsRoot;
        [SerializeField] Button creditsBackButton;
        [SerializeField] SettingsPanel settings;
        [SerializeField] ConfirmDialog confirm;

        Button bonusButton;

        void Awake()
        {
            CreateBonusButton(); // cloned before any runtime listeners are added
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            continueButton.onClick.AddListener(ContinueGame);
            startButton.onClick.AddListener(StartGame);
            settingsButton.onClick.AddListener(() => { mainButtons.SetActive(false); settings.Open(() => mainButtons.SetActive(true)); });
            creditsButton.onClick.AddListener(() => { mainButtons.SetActive(false); creditsRoot.SetActive(true); });
            creditsBackButton.onClick.AddListener(() => { creditsRoot.SetActive(false); mainButtons.SetActive(true); AudioManager.PlayUI(SfxId.UIBack); });
            exitButton.onClick.AddListener(() => confirm.Show(PauseMenu.ExitMessage, "Yes", "No", SceneLoader.QuitGame));
            creditsRoot.SetActive(false);

            int savedDay = GameSession.SavedDay();
            bool canContinue = GameSession.HasSave && savedDay > 0 && savedDay < campaign.MainDays;
            continueButton.gameObject.SetActive(canContinue);
            if (canContinue) continueLabel.text = $"CONTINUE (DAY {savedDay + 1})";
        }

        void Update()
        {
            if (UnityEngine.InputSystem.Keyboard.current == null || !UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) return;
            if (confirm.IsOpen) confirm.Cancel();
            else if (settings.IsOpen) settings.Close();
            else if (creditsRoot.activeSelf) { creditsRoot.SetActive(false); mainButtons.SetActive(true); }
        }

        void ContinueGame()
        {
            if (GameSession.LoadSave()) SceneLoader.Load(SceneLoader.GameScene);
            else StartGame();
        }

        void StartGame()
        {
            if (GameSession.HasSave && GameSession.SavedDay() > 0 && GameSession.SavedDay() < campaign.MainDays)
            {
                confirm.Show("Start a new week? Your saved campaign progress will be overwritten.", "New Game", "Cancel", BeginNew);
                return;
            }
            BeginNew();
        }

        /// <summary>
        /// FNAF-style: finishing the week unlocks DAY 6 here, and beating it marks the button BEATEN.
        /// The button is cloned from Start Game at runtime so the menu scene needs no rebuild.
        /// </summary>
        void CreateBonusButton()
        {
            if (campaign == null || !campaign.HasBonusDay || !GameSession.BonusDayUnlocked || startButton == null) return;
            var go = Instantiate(startButton.gameObject, startButton.transform.parent);
            go.name = "Day6";
            go.transform.SetSiblingIndex(startButton.transform.GetSiblingIndex() + 1);
            bonusButton = go.GetComponent<Button>();
            bonusButton.onClick.RemoveAllListeners();
            var img = go.GetComponent<Image>();
            if (img != null) img.color = new Color(0.55f, 0.06f, 0.08f);
            var label = go.GetComponentInChildren<TMP_Text>();
            if (label != null) label.text = GameSession.BonusDayBeaten ? "DAY 6  <color=#FFD54A>(BEATEN)</color>" : "DAY 6";
            bonusButton.onClick.AddListener(StartBonusDay);
            // Six buttons: tighten the column so it stays clear of the subtitle.
            var layout = startButton.transform.parent.GetComponent<VerticalLayoutGroup>();
            if (layout != null) layout.spacing = Mathf.Min(layout.spacing, 8f);
        }

        void StartBonusDay()
        {
            GameSession.StartBonusDay(campaign.BonusDayIndex);
            SceneLoader.Load(SceneLoader.GameScene);
        }

        void BeginNew()
        {
            GameSession.NewCampaign();
            SceneLoader.Load(SceneLoader.GameScene);
        }
    }
}
