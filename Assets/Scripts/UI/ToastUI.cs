using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>One notification toast. Slides in, waits, fades out, destroys itself.</summary>
    public class ToastUI : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Image accent;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text bodyText;
        [SerializeField] RectTransform content;

        bool dismissing;

        public void Setup(string title, string body, Color color, float duration)
        {
            titleText.text = title;
            titleText.color = color;
            bodyText.text = body;
            accent.color = color;
            StartCoroutine(Life(duration));
        }

        IEnumerator Life(float duration)
        {
            group.alpha = 0f;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.2f)
            {
                group.alpha = t;
                if (content != null) content.anchoredPosition = new Vector2(Mathf.Lerp(60f, 0f, t), 0f);
                yield return null;
            }
            group.alpha = 1f;
            if (content != null) content.anchoredPosition = Vector2.zero;
            float elapsed = 0f;
            while (elapsed < duration && !dismissing)
            {
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return FadeOut();
        }

        public void Dismiss()
        {
            if (dismissing || !isActiveAndEnabled) return;
            dismissing = true;
            StopAllCoroutines();
            StartCoroutine(FadeOut());
        }

        IEnumerator FadeOut()
        {
            dismissing = true;
            float a = group.alpha;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
            {
                group.alpha = Mathf.Lerp(a, 0f, t);
                yield return null;
            }
            Destroy(gameObject);
        }
    }
}
