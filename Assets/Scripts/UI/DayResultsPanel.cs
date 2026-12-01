using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>End-of-day statistics, the final week summary after day 5, and the day 6 (bonus) results.</summary>
    public class DayResultsPanel : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text headerText;
        [SerializeField] TMP_Text outcomeText;
        [SerializeField] TMP_Text statsLeftText;
        [SerializeField] TMP_Text statsRightText;
        [SerializeField] TMP_Text rankText;
        [SerializeField] Button primaryButton;
        [SerializeField] TMP_Text primaryLabel;
        [SerializeField] Button menuButton;

        ResultsMode mode;

        void Awake()
        {
            primaryButton.onClick.AddListener(OnPrimary);
            menuButton.onClick.AddListener(() =>
            {
                if (mode == ResultsMode.WeekOver) GameSession.ClearSave();
                GameManager.Instance.GoToMainMenu();
            });
            root.SetActive(false);
        }

        public void Show(DayStats day, ResultsMode resultsMode, CampaignConfig campaign, ScoringConfig scoring)
        {
            mode = resultsMode;
            root.SetActive(true);

            if (mode == ResultsMode.BonusDay)
            {
                var outcome = day.Outcome;
                bool won = outcome == DayOutcome.Victory;
                headerText.text = $"<color=#FF3B3B>DAY {day.dayIndex + 1}</color> - " + (won ? "SURVIVED" : day.endedEarly ? "GAVE UP" : "MIDNIGHT");
                outcomeText.text = won
                    ? "<color=#5CE08A>YOU ACTUALLY DID IT</color>\n<size=55%><color=#C8CCD8>Every review posted on the worst day of your life. DAY 6 is marked BEATEN on the main menu. Go outside. Please.</color></size>"
                    : $"<color={OutcomeColor(outcome)}>{(outcome == DayOutcome.Partial ? "SO CLOSE" : "DESTROYED")}</color>\n<size=55%><color=#C8CCD8>{day.reviewsCompleted}/{day.reviewsRequired} reviews. Day 6 was not meant to be beaten. Try again?</color></size>";
                FillStats(day);
                var rank = scoring.GetRank(day.score, 1);
                rankText.text = $"<size=60%><color=#9AA0AE>DAY 6 SCORE</color></size>\n<color=#FFD54A>{day.score}</color>\n<size=60%><color=#9AA0AE>RANK</color></size>\n<color=#FF5C8A>{rank.name}</color>\n<size=50%><color=#C8CCD8>{rank.blurb}</color></size>";
                primaryLabel.text = "TRY DAY 6 AGAIN";
            }
            else if (mode == ResultsMode.Day)
            {
                var outcome = day.Outcome;
                headerText.text = day.endedEarly ? $"DAY {day.dayIndex + 1} - LIGHTS OUT" : $"DAY {day.dayIndex + 1} - MIDNIGHT";
                outcomeText.text = $"<color={OutcomeColor(outcome)}>{DayOutcomeText.Title(outcome)}</color>\n<size=55%><color=#C8CCD8>{DayOutcomeText.Blurb(outcome)}</color></size>";
                FillStats(day);
                var rank = scoring.GetRank(day.score, 1);
                rankText.text = $"<size=60%><color=#9AA0AE>DAY SCORE</color></size>\n<color=#FFD54A>{day.score}</color>\n<size=60%><color=#9AA0AE>RANK</color></size>\n<color=#FF5C8A>{rank.name}</color>\n<size=50%><color=#C8CCD8>{rank.blurb}</color></size>";
                primaryLabel.text = $"START DAY {day.dayIndex + 2}";
            }
            else
            {
                var total = GameSession.Totals();
                int days = GameSession.CompletedDays.Count;
                var outcome = CampaignOutcome(total, days, campaign);
                headerText.text = "THE WEEK IS OVER";
                outcomeText.text = $"<color={OutcomeColor(outcome)}>{CampaignTitle(outcome)}</color>\n<size=55%><color=#C8CCD8>{total.reviewsCompleted} reviews posted across {days} days.</color></size>";
                FillStats(total);
                var rank = scoring.GetRank(total.score, days);
                rankText.text = $"<size=60%><color=#9AA0AE>FINAL SCORE</color></size>\n<color=#FFD54A>{total.score}</color>\n<size=60%><color=#9AA0AE>FINAL RANK</color></size>\n<color=#FF5C8A>{rank.name}</color>\n<size=50%><color=#C8CCD8>{rank.blurb}</color></size>";
                if (campaign.HasBonusDay)
                {
                    outcomeText.text += "\n<size=50%><color=#FF3B3B>...the week isn't over. DAY 6 UNLOCKED.</color></size>";
                    primaryLabel.text = "<color=#FF3B3B>DAY 6</color>";
                }
                else primaryLabel.text = "NEW CAMPAIGN";
            }
        }

        void FillStats(DayStats s)
        {
            statsLeftText.text =
                $"Reviews completed  <color=#FFFFFF>{s.reviewsCompleted}/{s.reviewsRequired}</color>\n" +
                $"Arguments won  <color=#5CE08A>{s.argumentsWon}</color>\n" +
                $"Arguments lost  <color=#FF5C5C>{s.argumentsLost}</color>\n" +
                $"Distractions completed  <color=#5CE08A>{s.distractionsCompleted}</color>\n" +
                $"Distractions ignored  <color=#FF5C5C>{s.distractionsIgnored}</color>\n" +
                $"Forum warnings / bans  {s.warnings} / {s.bans}";
            statsRightText.text =
                $"Trash thrown  {s.trashThrown}   <color=#FF5C5C>Mom yelled  {s.momYells}</color>\n" +
                $"Coke consumed  {s.colaConsumed}\n" +
                $"Food consumed  {s.foodConsumed}\n" +
                $"Keyboard presses  {s.keyPresses}\n" +
                $"Time reviewing  {ProfileApp.FormatTime(s.secondsReviewing)}\n" +
                $"Reputation  <color=#FF5C8A>{s.reputation}</color>";
        }

        static DayOutcome CampaignOutcome(DayStats total, int days, CampaignConfig campaign)
        {
            if (total.reviewsCompleted <= 0) return DayOutcome.Failure;
            if (total.reviewsCompleted >= total.reviewsRequired && days >= campaign.MainDays) return DayOutcome.Victory;
            return DayOutcome.Partial;
        }

        static string CampaignTitle(DayOutcome o)
        {
            switch (o)
            {
                case DayOutcome.Victory: return "TOTAL VICTORY";
                case DayOutcome.Partial: return "PARTIAL VICTORY";
                default: return "FAILURE";
            }
        }

        static string OutcomeColor(DayOutcome o)
        {
            switch (o)
            {
                case DayOutcome.Victory: return "#5CE08A";
                case DayOutcome.Partial: return "#FFD54A";
                default: return "#FF5C5C";
            }
        }

        void OnPrimary()
        {
            var gm = GameManager.Instance;
            switch (mode)
            {
                case ResultsMode.BonusDay: gm.RestartDay(); break;
                case ResultsMode.WeekOver:
                    if (gm.Campaign.HasBonusDay) gm.StartBonusDay();
                    else gm.StartNewCampaign();
                    break;
                default: gm.NextDay(); break;
            }
        }
    }
}
