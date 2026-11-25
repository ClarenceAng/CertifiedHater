using System;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Data for the whole campaign: day length, review quota and per-day content.
    /// The main week is every day before the first bonus day; bonus days (day 6) unlock after the week is over.
    /// </summary>
    [CreateAssetMenu(menuName = "Certified Hater/Campaign Config", fileName = "CampaignConfig")]
    public class CampaignConfig : ScriptableObject
    {
        [Tooltip("Real-time seconds one in-game day lasts (8:00 AM to midnight).")]
        public float realSecondsPerDay = 600f;
        public int startHour = 8;
        public int endHour = 24;
        [Tooltip("Reviews needed each day for a full victory.")]
        public int reviewsPerDay = 5;
        public DayConfig[] days = new DayConfig[0];

        /// <summary>Every day, bonus days included.</summary>
        public int TotalDays => days.Length;

        /// <summary>Days in the main week (the ones before the first bonus day).</summary>
        public int MainDays
        {
            get
            {
                if (days == null) return 0;
                for (int i = 0; i < days.Length; i++)
                    if (days[i] != null && days[i].bonus) return i;
                return days.Length;
            }
        }

        public bool HasBonusDay => MainDays < TotalDays;

        /// <summary>Index of the bonus day (day 6), or -1 if there is none.</summary>
        public int BonusDayIndex => HasBonusDay ? MainDays : -1;

        public DayConfig GetDay(int index)
        {
            if (days == null || days.Length == 0) return new DayConfig();
            return days[Mathf.Clamp(index, 0, days.Length - 1)];
        }
    }

    [Serializable]
    public class DayConfig
    {
        public string dayName = "Monday";
        [TextArea] public string tagline = "";
        [Tooltip("Bonus day (FNAF-style day 6): not part of the week, unlocked by finishing it.")]
        public bool bonus;
        public AnimeGameData[] games = new AnimeGameData[0];

        [Header("Distractions")]
        [Tooltip("Random delay range (real seconds) between distraction events.")]
        public Vector2 distractionInterval = new Vector2(30f, 60f);
        [Tooltip("Multiplier on the distraction interval at midnight (lower = the evening gets more frantic).")]
        [Range(0.1f, 1f)] public float lateDayIntervalMultiplier = 0.75f;
        [Tooltip("Most tasks that can be pending at once (the full-bin chore can always force its way in).")]
        [Min(1)] public int maxConcurrentTasks = 2;
        [Tooltip("The same task can be pending more than once (three Cokes at once).")]
        public bool allowDuplicateTasks;
        [Tooltip("Multiplier on every task deadline.")]
        [Range(0.2f, 2f)] public float deadlineMultiplier = 1f;
        [Tooltip("Chance that trash meant for the desk lands on the floor instead (you have to stand up and walk). Food always spawns on the desk.")]
        [Range(0f, 1f)] public float floorSpawnChance = 0f;
        [Tooltip("Every ignored task brings Mom in, not just the trash.")]
        public bool momYellsOnAnyIgnored;
        [Tooltip("What Mom yells about ignored non-trash tasks today (falls back to the task's own lines).")]
        [TextArea] public string[] momLines = new string[0];

        [Header("Reviews")]
        [Tooltip("Multiplier applied to each game's required review progress.")]
        public float progressMultiplier = 1f;

        [Header("Forum")]
        [Tooltip("Random delay range (real seconds) between forum notifications while reviewing.")]
        public Vector2 forumNotificationInterval = new Vector2(18f, 30f);
        [Tooltip("Chance a forum notification is an argument. 0 or less = use the argument config's value.")]
        [Range(0f, 1f)] public float argumentChance = 0.2f;
        [Tooltip("Multiplier on the meter needed to win an argument (longer arguments).")]
        public float argumentWinMultiplier = 1f;
        [Tooltip("Multiplier on how hard opponents hit back each reply.")]
        public float opponentPressureMultiplier = 1f;
        [Tooltip("Multiplier on how long they wait for your reply before claiming the round.")]
        [Range(0.1f, 2f)] public float replyTimeoutMultiplier = 1f;
        [Tooltip("Start the day with this reputation instead of the carried-over one (-1 = carry over).")]
        public int fixedReputation = -1;

        [Tooltip("Pieces of trash already lying around when the day starts.")]
        public int initialClutter = 0;

        [Header("Slobbiness (gets worse every day)")]
        [Tooltip("Pieces of trash per trash alert. All of them must be binned before the deadline.")]
        [Min(1)] public int trashPerEvent = 1;
        [Tooltip("Multiplier on how often the trash alert is picked by the scheduler.")]
        public float trashEventWeight = 1f;
        [Tooltip("Extra pieces of mess (wrappers, cups) dropped around you after every meal or drink.")]
        public int mealMess = 0;
        [Tooltip("Multiplier on every piece of trash today (alert pieces, meal mess, starting clutter). Fractions carry over between alerts, so 0.75 means exactly 25% less trash over the day.")]
        [Range(0.1f, 1f)] public float trashMultiplier = 1f;

        public float TrashMultiplier => trashMultiplier > 0f ? trashMultiplier : 1f;
    }
}
