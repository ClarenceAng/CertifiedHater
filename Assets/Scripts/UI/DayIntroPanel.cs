using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>Title card shown at the start of each day. The clock does not run until it is dismissed.</summary>
    public class DayIntroPanel : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text dayText;
        [SerializeField] TMP_Text taglineText;
        [SerializeField] TMP_Text objectiveText;
        [SerializeField] Button startButton;

        Action onStart;

        void Awake()
        {
            startButton.onClick.AddListener(Begin);
        }

        public void Show(int dayIndex, CampaignConfig campaign, DayConfig day, Action started)
        {
            onStart = started;
            dayText.text = day.bonus
                ? $"<color=#FF3B3B>DAY {dayIndex + 1}</color> <size=50%><color=#9AA0AE>OF {campaign.MainDays}</color></size>\n<size=55%><color=#FF3B3B>{day.dayName.ToUpperInvariant()}</color></size>"
                : $"DAY {dayIndex + 1} <size=50%><color=#9AA0AE>OF {campaign.MainDays}</color></size>\n<size=55%>{day.dayName.ToUpperInvariant()}</size>";
            taglineText.text = day.tagline;
            objectiveText.text =
                $"Post <color=#FF5C8A>{Mathf.Min(campaign.reviewsPerDay, day.games.Length)} hateful reviews</color> before <color=#FFD54A>midnight</color>.\n" +
                "You're too fatigued to type while a task is pending. Bin your trash quickly or <color=#FF5C5C>Mom yells</color>.\n" +
                TodayLine(dayIndex, day) +
                "If someone replies to your review, you can't write until you <color=#FF5C8A>win</color> the argument. Read your opponent.\n\n" +
                "<size=80%><color=#9AA0AE>WASD move  -  Mouse look  -  Shift sprint  -  E interact / put in a bin  -  Q put back  -  Esc pause\n" +
                "At the PC: any key types  -  Esc leaves the PC  -  Space stands up from the chair</color></size>";
            root.SetActive(true);
        }

        /// <summary>What got worse today (slobbiness, forum traffic from your reputation), without numbers.</summary>
        static string TodayLine(int dayIndex, DayConfig day)
        {
            var parts = new System.Collections.Generic.List<string>();
            if (day.momYellsOnAnyIgnored) parts.Add("<color=#FF3B3B>Mom is home all day: ignore ANY task and she storms in</color>");
            if (day.allowDuplicateTasks) parts.Add("tasks stack on top of each other");
            if (day.floorSpawnChance >= 0.35f) parts.Add("half your trash ends up on the floor");
            else if (day.floorSpawnChance > 0f) parts.Add("trash starts landing on the floor");
            if (day.trashPerEvent > 1) parts.Add("trash piles up faster");
            if (day.mealMess > 0) parts.Add("meals get messier");
            if (day.fixedReputation >= 0) parts.Add("your main got banned, so you're on a fresh alt account");
            var am = ArgumentManager.Instance;
            int rep = ScoreManager.Instance != null ? ScoreManager.Instance.Reputation : GameSession.Reputation;
            float activity = am != null ? am.ActivityFor(rep) : 1f;
            if (activity > 1.01f) parts.Add("your reputation is drawing <color=#FF5C8A>more haters</color> to the forum");
            else if (activity < 0.99f) parts.Add("the forum has gone a little quiet");
            if (parts.Count == 0) return "";
            return "<color=#FF9F43>Today: " + string.Join(", ", parts) + ".</color>\n";
        }

        void Begin()
        {
            if (!root.activeSelf) return;
            root.SetActive(false);
            AudioManager.PlayUI(SfxId.UIClick);
            var cb = onStart;
            onStart = null;
            cb?.Invoke();
        }
    }
}
