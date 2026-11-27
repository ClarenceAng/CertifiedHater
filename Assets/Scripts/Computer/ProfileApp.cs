using TMPro;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Profile page with today's and lifetime statistics.</summary>
    public class ProfileApp : MonoBehaviour
    {
        [SerializeField] TMP_Text nameText;
        [SerializeField] TMP_Text todayText;
        [SerializeField] TMP_Text lifetimeText;

        float timer;

        void OnEnable()
        {
            Refresh();
        }

        void Update()
        {
            timer += Time.unscaledDeltaTime;
            if (timer < 0.5f) return;
            timer = 0f;
            Refresh();
        }

        void Refresh()
        {
            var sm = ScoreManager.Instance;
            if (sm == null) return;
            var s = sm.Stats;
            var rank = sm.Scoring != null ? sm.Scoring.GetRank(s.score, 1).name : "";
            nameText.text = $"{ArgumentManager.PlayerName}\n<size=60%><color=#9AA0AE>Reputation</color> <color=#FFD54A>{s.reputation}</color>   <color=#9AA0AE>Today's rank</color> <color=#FF5C8A>{rank}</color></size>";

            todayText.text =
                $"<b>TODAY</b>\n" +
                $"Score: <color=#FFD54A>{s.score}</color>\n" +
                $"Reviews completed: {s.reviewsCompleted}/{s.reviewsRequired}\n" +
                $"Arguments started: {s.argumentsStarted}\n" +
                $"Arguments won: {s.argumentsWon}\n" +
                $"Arguments lost: {s.argumentsLost}\n" +
                $"Total keyboard presses: {s.keyPresses}\n" +
                $"Distractions completed: {s.distractionsCompleted}\n" +
                $"Distractions ignored: {s.distractionsIgnored}\n" +
                $"Forum warnings: {s.warnings}   Bans: {s.bans}\n" +
                $"Time spent reviewing: {FormatTime(s.secondsReviewing)}";

            var t = GameSession.Totals();
            lifetimeText.text =
                $"<b>PREVIOUS DAYS ({GameSession.CompletedDays.Count})</b>\n" +
                $"Score: <color=#FFD54A>{t.score}</color>\n" +
                $"Reviews: {t.reviewsCompleted}\n" +
                $"Arguments won/lost: {t.argumentsWon}/{t.argumentsLost}\n" +
                $"Keyboard presses: {t.keyPresses}\n" +
                $"Trash thrown: {t.trashThrown}\n" +
                $"Colas: {t.colaConsumed}   Food: {t.foodConsumed}";
        }

        public static string FormatTime(float seconds)
        {
            int s = Mathf.FloorToInt(seconds);
            return $"{s / 60}m {s % 60:00}s";
        }
    }
}
