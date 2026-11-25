using System;

namespace CertifiedHater
{
    /// <summary>Plain serializable record of everything that happened during one in-game day.</summary>
    [Serializable]
    public class DayStats
    {
        public int dayIndex;
        public int score;
        public int reviewsCompleted;
        public int reviewsRequired;
        public int argumentsStarted;
        public int argumentsWon;
        public int argumentsLost;
        public int argumentsDisengaged;
        public int keyPresses;
        public int distractionsCompleted;
        public int distractionsIgnored;
        public int trashThrown;
        public int binsEmptied;
        public int colaConsumed;
        public int foodConsumed;
        public int warnings;
        public int bans;
        public int momYells;
        public int reputation;
        public float secondsReviewing;
        public bool endedEarly;

        public void Accumulate(DayStats other)
        {
            score += other.score;
            reviewsCompleted += other.reviewsCompleted;
            reviewsRequired += other.reviewsRequired;
            argumentsStarted += other.argumentsStarted;
            argumentsWon += other.argumentsWon;
            argumentsLost += other.argumentsLost;
            argumentsDisengaged += other.argumentsDisengaged;
            keyPresses += other.keyPresses;
            distractionsCompleted += other.distractionsCompleted;
            distractionsIgnored += other.distractionsIgnored;
            trashThrown += other.trashThrown;
            binsEmptied += other.binsEmptied;
            colaConsumed += other.colaConsumed;
            foodConsumed += other.foodConsumed;
            warnings += other.warnings;
            bans += other.bans;
            momYells += other.momYells;
            secondsReviewing += other.secondsReviewing;
            reputation = other.reputation;
        }

        public DayOutcome Outcome
        {
            get
            {
                if (reviewsCompleted <= 0) return DayOutcome.Failure;
                if (reviewsCompleted >= reviewsRequired) return DayOutcome.Victory;
                return DayOutcome.Partial;
            }
        }
    }

    public enum DayOutcome { Failure, Partial, Victory }

    public static class DayOutcomeText
    {
        public static string Title(DayOutcome o)
        {
            switch (o)
            {
                case DayOutcome.Victory: return "VICTORY";
                case DayOutcome.Partial: return "PARTIAL VICTORY";
                default: return "FAILURE";
            }
        }

        public static string Blurb(DayOutcome o)
        {
            switch (o)
            {
                case DayOutcome.Victory: return "Every game got the hate it deserved.";
                case DayOutcome.Partial: return "Some games escaped your wrath. For now.";
                default: return "Not a single review posted. Did you... touch grass?";
            }
        }
    }
}
