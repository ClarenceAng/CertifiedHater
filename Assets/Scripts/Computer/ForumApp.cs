using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Forum app: notification feed, the active argument thread, or the ban screen.</summary>
    public class ForumApp : MonoBehaviour
    {
        [Header("Views")]
        [SerializeField] GameObject feedView;
        [SerializeField] GameObject threadView;
        [SerializeField] GameObject banView;

        [Header("Feed")]
        [SerializeField] RectTransform feedContainer;
        [SerializeField] TMP_Text feedEmptyText;

        [Header("Thread")]
        [SerializeField] TMP_Text threadTitle;
        [SerializeField] RectTransform threadContainer;
        [SerializeField] ScrollRect threadScroll;
        [SerializeField] RectTransform optionsContainer;
        [SerializeField] ResponseButtonUI optionPrefab;
        [SerializeField] Button disengageButton;
        [SerializeField] TMP_Text disengageLabel;
        [SerializeField] TMP_Text typingText;
        [SerializeField] TMP_Text timerText;
        [SerializeField] TMP_Text escalationText;
        [SerializeField] Image[] escalationPips = new Image[0];
        [SerializeField] RectTransform meterFill;
        [SerializeField] TMP_Text meterText;

        [Header("Ban")]
        [SerializeField] TMP_Text banText;

        [Header("Prefabs")]
        [SerializeField] ForumMessageUI messagePrefab;

        readonly List<ForumMessageUI> feedItems = new List<ForumMessageUI>();
        readonly List<ForumMessageUI> threadItems = new List<ForumMessageUI>();
        readonly List<ResponseButtonUI> optionItems = new List<ResponseButtonUI>();
        int shownMessages = -1;
        bool showClosedThread = true;

        void Awake()
        {
            disengageButton.onClick.AddListener(OnDisengage);
        }

        void OnEnable()
        {
            var am = ArgumentManager.Instance;
            if (am != null)
            {
                am.OnThreadChanged += Refresh;
                am.OnFeedChanged += Refresh;
            }
            shownMessages = -1;
            Refresh();
        }

        void OnDisable()
        {
            var am = ArgumentManager.Instance;
            if (am == null) return;
            am.OnThreadChanged -= Refresh;
            am.OnFeedChanged -= Refresh;
        }

        void OnDisengage()
        {
            var am = ArgumentManager.Instance;
            if (am == null) return;
            if (am.InArgument) am.Disengage();
            else showClosedThread = false;
            Refresh();
        }

        void Refresh()
        {
            var am = ArgumentManager.Instance;
            if (am == null) return;
            if (am.InArgument) showClosedThread = true;

            bool banned = am.IsBanned;
            bool thread = !banned && am.Current != null && (am.InArgument || showClosedThread);
            banView.SetActive(banned);
            threadView.SetActive(thread);
            feedView.SetActive(!banned && !thread);

            if (thread) RefreshThread(am);
            else if (!banned) RefreshFeed(am);
        }

        void RefreshFeed(ArgumentManager am)
        {
            var feed = am.Feed;
            while (feedItems.Count < feed.Count) feedItems.Add(Instantiate(messagePrefab, feedContainer));
            for (int i = 0; i < feedItems.Count; i++)
            {
                bool used = i < feed.Count;
                feedItems[i].gameObject.SetActive(used);
                // newest first
                if (used) feedItems[i].Bind(feed[feed.Count - 1 - i]);
            }
            feedEmptyText.gameObject.SetActive(feed.Count == 0);
        }

        void RefreshThread(ArgumentManager am)
        {
            var c = am.Current;
            threadTitle.text = $"RE: Your review of <color=#FF5C8A>{c.gameTitle}</color>  <size=70%><color=#9AA0AE>vs {c.scenario.opponentName}</color></size>";

            while (threadItems.Count < c.messages.Count) threadItems.Add(Instantiate(messagePrefab, threadContainer));
            for (int i = 0; i < threadItems.Count; i++)
            {
                bool used = i < c.messages.Count;
                threadItems[i].gameObject.SetActive(used);
                if (used) threadItems[i].Bind(c.messages[i]);
            }
            if (shownMessages != c.messages.Count)
            {
                shownMessages = c.messages.Count;
                Canvas.ForceUpdateCanvases();
                threadScroll.verticalNormalizedPosition = 0f;
            }

            while (optionItems.Count < c.options.Count) optionItems.Add(Instantiate(optionPrefab, optionsContainer));
            for (int i = 0; i < optionItems.Count; i++)
            {
                bool used = i < c.options.Count;
                optionItems[i].gameObject.SetActive(used);
                if (used) optionItems[i].Bind(c.options[i], i, OnOptionClicked);
            }

            // No surrender: the thread can only be closed once it's over (won, or locked by a ban).
            disengageButton.gameObject.SetActive(c.IsOver);
            disengageLabel.text = "CLOSE THREAD";
            typingText.text = c.opponentTyping ? $"<color=#9AA0AE>{c.scenario.opponentName} is typing...</color>" : "";

            for (int i = 0; i < escalationPips.Length; i++)
            {
                bool lit = i < c.level;
                Color hot = Color.Lerp(new Color(1f, 0.8f, 0.3f), new Color(1f, 0.2f, 0.25f), i / 4f);
                escalationPips[i].color = lit ? hot : new Color(0.22f, 0.24f, 0.32f);
            }
            string round = c.roundsLost > 0 ? $"  <color=#FF5C5C>ROUND {c.roundsLost + 1}</color>" : "";
            escalationText.text = c.IsOver ? ResultText(c.result) : $"ESCALATION {c.level}/5: <b>{ArgumentManager.LevelName(c.level)}</b>{round}";
            UpdateMeter(am);
        }

        void UpdateMeter(ArgumentManager am)
        {
            var c = am.Current;
            float range = am.WinThreshold;
            float v = Mathf.Clamp(c.meter / range, -1f, 1f); // -1 = they win, +1 = you win
            meterFill.anchorMin = new Vector2(Mathf.Min(0.5f, 0.5f + v * 0.5f), 0f);
            meterFill.anchorMax = new Vector2(Mathf.Max(0.5f, 0.5f + v * 0.5f), 1f);
            var img = meterFill.GetComponent<Image>();
            if (img != null) img.color = v >= 0f ? new Color(1f, 0.32f, 0.55f) : new Color(0.4f, 0.6f, 1f);
            meterText.text = v > 0.15f ? "The crowd is on YOUR side" : v < -0.15f ? "The crowd is siding with THEM" : "The crowd is undecided";
        }

        static string ResultText(ArgumentResult r)
        {
            switch (r)
            {
                case ArgumentResult.Won: return "<color=#5CE08A>ARGUMENT WON</color>";
                case ArgumentResult.Banned: return "<color=#FF5C5C>THREAD LOCKED - YOU GOT BANNED</color>";
                default: return "<color=#9AA0AE>THREAD CLOSED</color>";
            }
        }

        void OnOptionClicked(int index)
        {
            ArgumentManager.Instance?.Respond(index);
        }

        void Update()
        {
            var am = ArgumentManager.Instance;
            if (am == null) return;
            if (am.IsBanned)
            {
                if (!banView.activeSelf) Refresh();
                banText.text = $"YOU ARE TEMPORARILY BANNED\n<size=60%><color=#FF5C5C>{ScoreManager.FormatDelta(am.LastBanPenalty)} points   {ArgumentManager.BanRepPenalty} reputation</color>\nForum access returns in {Mathf.CeilToInt(am.BanTimeLeft)}s.\nYou can still write and submit reviews.</size>";
            }
            else if (banView.activeSelf) Refresh();

            if (am.InArgument && threadView.activeSelf)
            {
                var c = am.Current;
                timerText.text = c.opponentTyping ? "" : $"<color=#FF9F43>Reply within {Mathf.CeilToInt(c.replyTimer)}s or they claim the round</color>";
            }
            else if (timerText != null) timerText.text = "";
        }
    }
}
