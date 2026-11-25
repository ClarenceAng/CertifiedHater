using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CertifiedHater
{
    public enum GamePhase { Loading, Intro, Playing, Paused, DayOver }

    /// <summary>Which results screen to show at the end of a day.</summary>
    public enum ResultsMode { Day, WeekOver, BonusDay }

    /// <summary>
    /// Day flow for the Bedroom scene: intro card -> playing -> (pause) -> midnight/sleep -> results.
    /// Also owns pausing, the cursor state and modal confirmations.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Data")]
        [SerializeField] CampaignConfig campaign;
        [SerializeField] int trashBinCapacity = 5;

        [Header("Systems")]
        [SerializeField] TimeManager timeManager;
        [SerializeField] ScoreManager scoreManager;
        [SerializeField] ReviewManager reviewManager;
        [SerializeField] DistractionManager distractionManager;
        [SerializeField] ArgumentManager argumentManager;
        [SerializeField] ConsumableSpawner spawner;

        [Header("UI")]
        [SerializeField] DayIntroPanel introPanel;
        [SerializeField] DayResultsPanel resultsPanel;
        [SerializeField] PauseMenu pauseMenu;
        [SerializeField] ConfirmDialog confirmDialog;

        bool modalOpen;

        public GamePhase Phase { get; private set; } = GamePhase.Loading;
        public bool IsPlaying => Phase == GamePhase.Playing;
        public int DayIndex { get; private set; }
        public DayConfig Day { get; private set; }
        /// <summary>True on the FNAF-style day 6.</summary>
        public bool IsBonusDay => Day != null && Day.bonus;
        public CampaignConfig Campaign => campaign;
        public ConfirmDialog Confirm => confirmDialog;

        public event Action<GamePhase> OnPhaseChanged;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            // The bonus day is only reachable through GameSession.StartBonusDay; a normal campaign stays in the week.
            int last = GameSession.PlayingBonusDay ? campaign.TotalDays - 1 : campaign.MainDays - 1;
            DayIndex = Mathf.Clamp(GameSession.CurrentDay, 0, Mathf.Max(0, last));
            Day = campaign.GetDay(DayIndex);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void Start()
        {
            timeManager.Init(campaign);
            timeManager.OnDayEnded += HandleMidnight;
            int reputation = Day.fixedReputation >= 0 ? Day.fixedReputation : GameSession.Reputation;
            scoreManager.BeginDay(DayIndex, campaign.reviewsPerDay, reputation);
            reviewManager.BeginDay(Day, campaign.reviewsPerDay);
            distractionManager.BeginDay(Day, trashBinCapacity);
            argumentManager.BeginDay(Day);
            if (spawner != null) spawner.SpawnInitialClutter(Mathf.RoundToInt(Day.initialClutter * Day.TrashMultiplier));

            SetPhase(GamePhase.Intro);
            introPanel.Show(DayIndex, campaign, Day, BeginPlaying);
        }

        void BeginPlaying()
        {
            SetPhase(GamePhase.Playing);
            timeManager.Running = true;
            AudioManager.Play(SfxId.DayStart);
            NotificationManager.Show("OBJECTIVE", "Post today's hateful reviews before midnight. Sit at the PC and press E on the monitor.", NotificationType.Info, 7f);
        }

        void SetPhase(GamePhase p)
        {
            Phase = p;
            OnPhaseChanged?.Invoke(p);
        }

        void Update()
        {
            UpdateCursor();

            var kb = Keyboard.current;
            if (kb == null || !kb.escapeKey.wasPressedThisFrame) return;

            if (confirmDialog != null && confirmDialog.IsOpen)
            {
                confirmDialog.Cancel();
                return;
            }
            if (Phase == GamePhase.Playing)
            {
                // On the PC, Escape leaves the computer. Anywhere else it pauses.
                var player = PlayerController.Instance;
                if (player != null && player.IsOnComputer) player.ExitComputer();
                else Pause();
            }
            else if (Phase == GamePhase.Paused && pauseMenu.IsOpen) pauseMenu.HandleEscape();
        }

        void UpdateCursor()
        {
            var player = PlayerController.Instance;
            bool locked = Phase == GamePhase.Playing && !modalOpen && player != null && !player.IsOnComputer;
            var mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != mode) Cursor.lockState = mode;
            if (Cursor.visible == locked) Cursor.visible = !locked;
        }

        // ---------------- Pause ----------------

        public void Pause()
        {
            if (Phase != GamePhase.Playing) return;
            SetPhase(GamePhase.Paused);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            pauseMenu.Show();
        }

        public void Resume()
        {
            if (Phase != GamePhase.Paused) return;
            pauseMenu.Hide();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SetPhase(GamePhase.Playing);
        }

        /// <summary>Freeze gameplay and ask a yes/no question.</summary>
        public void AskWhilePlaying(string message, string yes, string no, Action onYes)
        {
            if (Phase != GamePhase.Playing || confirmDialog == null) return;
            modalOpen = true;
            SetPhase(GamePhase.Paused);
            Time.timeScale = 0f;
            AudioListener.pause = true;
            confirmDialog.Show(message, yes, no,
                () => { CloseModal(); onYes?.Invoke(); },
                CloseModal);
        }

        void CloseModal()
        {
            modalOpen = false;
            if (Phase == GamePhase.Paused && !pauseMenu.IsOpen)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
                SetPhase(GamePhase.Playing);
            }
        }

        // ---------------- Day end ----------------

        public void RequestSleep()
        {
            if (!IsPlaying) return;
            string msg = reviewManager.AllComplete
                ? "All reviews are posted. Go to sleep and end the day?"
                : $"You've only posted {reviewManager.CompletedCount}/{reviewManager.RequiredCount} reviews.\nSleeping now ends the day early. Sleep anyway?";
            AskWhilePlaying(msg, "Sleep", "Stay up", () => EndDay(true));
        }

        void HandleMidnight()
        {
            NotificationManager.Show("MIDNIGHT", "The day is over. Your mom turned off the Wi-Fi.", NotificationType.Warning);
            EndDay(false);
        }

        public void EndDay(bool early)
        {
            if (Phase == GamePhase.DayOver) return;
            SetPhase(GamePhase.DayOver);
            Time.timeScale = 1f;
            AudioListener.pause = false;
            timeManager.Running = false;
            distractionManager.Stop();
            argumentManager.Disengage(); // an unresolved thread dies with the day

            var stats = scoreManager.Stats;
            stats.endedEarly = early;
            stats.reviewsRequired = reviewManager.RequiredCount;
            ResultsMode mode;
            if (IsBonusDay)
            {
                // Day 6 stands on its own: it never touches the week's save.
                GameSession.RecordBonusDay(stats);
                mode = ResultsMode.BonusDay;
            }
            else
            {
                GameSession.CompleteDay(stats);
                bool weekOver = GameSession.CurrentDay >= campaign.MainDays;
                if (weekOver && campaign.HasBonusDay) GameSession.UnlockBonusDay();
                mode = weekOver ? ResultsMode.WeekOver : ResultsMode.Day;
            }

            // Bed or midnight: the victory jingle only if every review is posted, otherwise the losing one.
            AudioManager.Play(DayEndSound(stats));
            resultsPanel.Show(stats, mode, campaign, scoreManager.Scoring);
        }

        public static SfxId DayEndSound(DayStats stats) => stats.Outcome == DayOutcome.Victory ? SfxId.DayEndGood : SfxId.DayEndBad;

        // ---------------- Navigation ----------------

        public void NextDay() => SceneLoader.Load(SceneLoader.GameScene);

        public void RestartDay() => SceneLoader.Load(SceneLoader.GameScene);

        public void GoToMainMenu() => SceneLoader.Load(SceneLoader.MainMenuScene);

        /// <summary>Play day 6. Coming from the end of the week, that week's save is finished with.</summary>
        public void StartBonusDay()
        {
            if (!campaign.HasBonusDay) return;
            if (!GameSession.PlayingBonusDay) GameSession.ClearSave();
            GameSession.StartBonusDay(campaign.BonusDayIndex);
            SceneLoader.Load(SceneLoader.GameScene);
        }

        public void StartNewCampaign()
        {
            GameSession.NewCampaign();
            SceneLoader.Load(SceneLoader.GameScene);
        }
    }
}
