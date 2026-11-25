using System;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Owns today's score, reputation and statistics. Every other system reports here.</summary>
    public class ScoreManager : MonoBehaviour
    {
        public static ScoreManager Instance { get; private set; }

        [SerializeField] ScoringConfig scoring;

        public DayStats Stats { get; private set; } = new DayStats();
        public ScoringConfig Scoring => scoring;
        public int Score => Stats.score;
        public int Reputation => Stats.reputation;

        /// <summary>(delta, reason) for every score change.</summary>
        public event Action<int, string> OnScoreChanged;
        public event Action OnStatsChanged;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void BeginDay(int dayIndex, int reviewsRequired, int startingReputation)
        {
            Stats = new DayStats
            {
                dayIndex = dayIndex,
                reviewsRequired = reviewsRequired,
                reputation = startingReputation
            };
            OnStatsChanged?.Invoke();
        }

        public void AddScore(int delta, string reason)
        {
            if (delta == 0) return;
            Stats.score += delta;
            OnScoreChanged?.Invoke(delta, reason);
            OnStatsChanged?.Invoke();
        }

        public void ChangeReputation(int delta)
        {
            if (delta == 0) return;
            Stats.reputation = Mathf.Clamp(Stats.reputation + delta, -999, 9999);
            OnStatsChanged?.Invoke();
        }

        /// <summary>Mutate a stat field and broadcast the change.</summary>
        public void Record(Action<DayStats> change)
        {
            change(Stats);
            OnStatsChanged?.Invoke();
        }

        public static string FormatDelta(int delta) => delta > 0 ? "+" + delta : delta.ToString();
    }
}
