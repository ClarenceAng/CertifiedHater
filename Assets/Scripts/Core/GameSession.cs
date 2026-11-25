using System;
using System.Collections.Generic;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Campaign state that survives scene loads (current day, finished days, reputation).
    /// Persisted to PlayerPrefs as JSON so the player can continue a campaign later.
    /// The bonus day (day 6) is unlocked separately and survives starting a new campaign, like FNAF's 6th night.
    /// </summary>
    public static class GameSession
    {
        const string SaveKey = "CH_CampaignSave";
        const string BonusUnlockedKey = "CH_BonusDayUnlocked";
        const string BonusBeatenKey = "CH_BonusDayBeaten";
        public const int DefaultReputation = 50;

        [Serializable]
        class SaveData
        {
            public int currentDay;
            public int reputation = DefaultReputation;
            public List<DayStats> days = new List<DayStats>();
        }

        static SaveData data = new SaveData();

        public static int CurrentDay => data.currentDay;
        public static int Reputation => data.reputation;
        public static IReadOnlyList<DayStats> CompletedDays => data.days;

        public static bool HasSave => PlayerPrefs.HasKey(SaveKey);

        /// <summary>True while the bonus day is being played. It is never written to the campaign save.</summary>
        public static bool PlayingBonusDay { get; private set; }

        public static bool BonusDayUnlocked => PlayerPrefs.GetInt(BonusUnlockedKey, 0) == 1;
        public static bool BonusDayBeaten => PlayerPrefs.GetInt(BonusBeatenKey, 0) == 1;

        public static void UnlockBonusDay()
        {
            PlayerPrefs.SetInt(BonusUnlockedKey, 1);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Sets up an in-memory session on the bonus day. The campaign save on disk is left alone,
        /// so a week in progress can still be continued afterwards.
        /// </summary>
        public static void StartBonusDay(int bonusDayIndex)
        {
            data = new SaveData { currentDay = bonusDayIndex, reputation = DefaultReputation };
            PlayingBonusDay = true;
        }

        /// <summary>The bonus day ended. A full victory earns the star on the main menu.</summary>
        public static void RecordBonusDay(DayStats stats)
        {
            if (stats != null && stats.Outcome == DayOutcome.Victory)
            {
                PlayerPrefs.SetInt(BonusBeatenKey, 1);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Forget the bonus unlock (tests and a full reset).</summary>
        public static void ResetBonusDay()
        {
            PlayerPrefs.DeleteKey(BonusUnlockedKey);
            PlayerPrefs.DeleteKey(BonusBeatenKey);
            PlayerPrefs.Save();
            PlayingBonusDay = false;
        }

        public static void NewCampaign()
        {
            PlayingBonusDay = false;
            data = new SaveData();
            Save();
        }

        public static bool LoadSave()
        {
            if (!HasSave) return false;
            try
            {
                var loaded = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                if (loaded == null) return false;
                data = loaded;
                PlayingBonusDay = false;
                if (data.days == null) data.days = new List<DayStats>();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Could not read campaign save: " + e.Message);
                return false;
            }
        }

        public static int SavedDay()
        {
            if (!HasSave) return 0;
            try
            {
                var loaded = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey));
                return loaded != null ? loaded.currentDay : 0;
            }
            catch { return 0; }
        }

        public static void CompleteDay(DayStats stats)
        {
            // Guard against recording the same day twice (e.g. double clicks on results).
            if (data.days.Count > data.currentDay) data.days.RemoveRange(data.currentDay, data.days.Count - data.currentDay);
            data.days.Add(stats);
            data.currentDay++;
            data.reputation = stats.reputation;
            Save();
        }

        public static DayStats Totals()
        {
            var total = new DayStats { reputation = data.reputation };
            foreach (var d in data.days) total.Accumulate(d);
            return total;
        }

        public static void ClearSave()
        {
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }
    }
}
