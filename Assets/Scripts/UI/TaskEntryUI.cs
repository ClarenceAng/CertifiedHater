using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>HUD row for an active distraction with a countdown bar.</summary>
    public class TaskEntryUI : MonoBehaviour
    {
        [SerializeField] TMP_Text label;
        [SerializeField] TMP_Text timeText;
        [SerializeField] RectTransform fill;
        [SerializeField] Image fillImage;

        public void Bind(ActiveDistraction a)
        {
            label.text = a.definition.taskLabel; // no piece count: find all of it yourself
            timeText.text = Mathf.CeilToInt(Mathf.Max(0f, a.timeRemaining)) + "s";
            fill.anchorMax = new Vector2(a.Normalized, 1f);
            if (fillImage != null)
                fillImage.color = a.Normalized > 0.33f ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.25f, 0.3f);
        }
    }
}
