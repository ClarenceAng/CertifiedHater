using System;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>All point values and rank thresholds in one tweakable asset.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Scoring Config", fileName = "ScoringConfig")]
    public class ScoringConfig : ScriptableObject
    {
        [Header("Rewards")]
        public int reviewCompleted = 100;
        public int argumentWon = 25;
        public int distractionCompleted = 10;
        public int allReviewsBonus = 100;

        [Header("Penalties")]
        public int distractionIgnored = -10;
        public int argumentLost = -15;
        public int forumWarning = -25;
        public int temporaryBan = -50;

        [Header("Ranks (thresholds are per day, multiplied by days played)")]
        public RankTier[] ranks = new RankTier[0];

        public RankTier GetRank(int score, int daysPlayed)
        {
            daysPlayed = Mathf.Max(1, daysPlayed);
            RankTier best = ranks.Length > 0 ? ranks[0] : new RankTier { name = "Touch Grass" };
            foreach (var r in ranks)
                if (score >= r.minScorePerDay * daysPlayed) best = r;
            return best;
        }
    }

    [Serializable]
    public class RankTier
    {
        public string name;
        public int minScorePerDay;
        [TextArea] public string blurb;
    }
}
