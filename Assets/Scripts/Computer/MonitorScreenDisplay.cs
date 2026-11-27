using TMPro;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>World-space canvas on the monitor so the screen shows the review from across the room.</summary>
    public class MonitorScreenDisplay : MonoBehaviour
    {
        [SerializeField] TMP_Text headerText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] CanvasGroup group;

        float timer;

        void Update()
        {
            var cm = ComputerManager.Instance;
            if (group != null) group.alpha = cm != null && cm.IsOpen ? 0f : 1f;

            timer += Time.deltaTime;
            if (timer < 0.2f) return;
            timer = 0f;

            var rm = ReviewManager.Instance;
            var s = rm != null ? rm.Active : null;
            if (s == null)
            {
                headerText.text = "MySmallAnimeList";
                var am = ArgumentManager.Instance;
                bodyText.text = am != null && am.InArgument
                    ? "<color=#FF5C5C>!! SOMEONE IS WRONG ON THE INTERNET !!</color>"
                    : rm != null && rm.AllComplete ? "Daily hate quota: COMPLETE" : "Pick a game to destroy.";
                progressFill.anchorMax = new Vector2(rm != null && rm.RequiredCount > 0 ? (float)rm.CompletedCount / rm.RequiredCount : 0f, 1f);
                return;
            }
            headerText.text = "Reviewing: " + s.game.title;
            string t = s.text.ToString();
            if (t.Length > 220) t = t.Substring(t.Length - 220);
            bodyText.text = t;
            progressFill.anchorMax = new Vector2(s.Normalized, 1f);
        }
    }
}
