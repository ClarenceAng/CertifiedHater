using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    public enum ComputerApp { Browse, Editor, Forum, Profile }

    /// <summary>The PC desktop: shows/hides the screen UI and switches between apps via the taskbar.</summary>
    public class ComputerManager : MonoBehaviour
    {
        public static ComputerManager Instance { get; private set; }

        static readonly Color TabIdle = new Color(0.16f, 0.17f, 0.24f);
        static readonly Color TabActive = new Color(1f, 0.32f, 0.55f);

        [SerializeField] CanvasGroup screenGroup;
        [Header("Apps")]
        [SerializeField] GameObject browseApp;
        [SerializeField] GameObject editorApp;
        [SerializeField] GameObject forumApp;
        [SerializeField] GameObject profileApp;
        [Header("Taskbar")]
        [SerializeField] Button browseTab;
        [SerializeField] Button editorTab;
        [SerializeField] Button forumTab;
        [SerializeField] Button profileTab;
        [SerializeField] Button leaveButton;
        [SerializeField] GameObject forumBadge;
        [SerializeField] TMP_Text forumBadgeText;
        [SerializeField] TMP_Text clockText;
        [SerializeField] TMP_Text windowTitle;

        Coroutine fade;

        public bool IsOpen { get; private set; }
        public ComputerApp CurrentApp { get; private set; } = ComputerApp.Browse;

        void Awake()
        {
            Instance = this;
            browseTab.onClick.AddListener(() => ShowApp(ComputerApp.Browse));
            editorTab.onClick.AddListener(() => ShowApp(ComputerApp.Editor));
            forumTab.onClick.AddListener(() => ShowApp(ComputerApp.Forum));
            profileTab.onClick.AddListener(() => ShowApp(ComputerApp.Profile));
            leaveButton.onClick.AddListener(() => { if (PlayerController.Instance != null) PlayerController.Instance.ExitComputer(); });
            screenGroup.alpha = 0f;
            screenGroup.blocksRaycasts = false;
            screenGroup.interactable = false;
            // Apps stay inactive until the PC is first opened, so their OnEnable runs after all managers exist.
            browseApp.SetActive(false);
            editorApp.SetActive(false);
            forumApp.SetActive(false);
            profileApp.SetActive(false);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open()
        {
            IsOpen = true;
            var reviews = ReviewManager.Instance;
            ShowApp(reviews != null && reviews.IsWritingReview ? ComputerApp.Editor : ComputerApp.Browse);
            FadeTo(1f);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            AudioManager.Play(SfxId.ComputerClose);
            FadeTo(0f);
        }

        void FadeTo(float target)
        {
            if (fade != null) StopCoroutine(fade);
            fade = StartCoroutine(FadeRoutine(target));
        }

        IEnumerator FadeRoutine(float target)
        {
            screenGroup.blocksRaycasts = target > 0.5f;
            screenGroup.interactable = target > 0.5f;
            float start = screenGroup.alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
            {
                screenGroup.alpha = Mathf.Lerp(start, target, t);
                yield return null;
            }
            screenGroup.alpha = target;
        }

        public void ShowApp(ComputerApp app)
        {
            var reviews = ReviewManager.Instance;
            if (app == ComputerApp.Editor && (reviews == null || !reviews.IsWritingReview)) app = ComputerApp.Browse;
            if (IsOpen && app != CurrentApp) AudioManager.PlayUI(SfxId.UIClick, 0.6f);
            SetAppsActive(app);
            if (app == ComputerApp.Forum && ArgumentManager.Instance != null) ArgumentManager.Instance.MarkRead();
        }

        void SetAppsActive(ComputerApp app)
        {
            CurrentApp = app;
            browseApp.SetActive(app == ComputerApp.Browse);
            editorApp.SetActive(app == ComputerApp.Editor);
            forumApp.SetActive(app == ComputerApp.Forum);
            profileApp.SetActive(app == ComputerApp.Profile);
            Tint(browseTab, app == ComputerApp.Browse);
            Tint(editorTab, app == ComputerApp.Editor);
            Tint(forumTab, app == ComputerApp.Forum);
            Tint(profileTab, app == ComputerApp.Profile);
            if (windowTitle != null)
            {
                switch (app)
                {
                    case ComputerApp.Browse: windowTitle.text = "MySmallAnimeList - Today's Hit List"; break;
                    case ComputerApp.Editor: windowTitle.text = "MySmallAnimeList - Review Editor"; break;
                    case ComputerApp.Forum: windowTitle.text = "MySmallAnimeList - Forums"; break;
                    case ComputerApp.Profile: windowTitle.text = "MySmallAnimeList - My Profile"; break;
                }
            }
        }

        static void Tint(Button b, bool active)
        {
            if (b != null && b.targetGraphic != null) b.targetGraphic.color = active ? TabActive : TabIdle;
        }

        void Update()
        {
            if (clockText != null && TimeManager.Instance != null) clockText.text = TimeManager.Instance.ClockString;

            var args = ArgumentManager.Instance;
            int unread = args != null ? args.UnreadCount : 0;
            if (IsOpen && CurrentApp == ComputerApp.Forum && unread > 0) { args.MarkRead(); unread = 0; }
            if (forumBadge != null) forumBadge.SetActive(unread > 0 || (args != null && args.InArgument));
            if (forumBadgeText != null) forumBadgeText.text = args != null && args.InArgument ? "!" : unread.ToString();

            var reviews = ReviewManager.Instance;
            if (editorTab != null) editorTab.interactable = reviews != null && reviews.IsWritingReview;
        }
    }
}
