using System.Collections;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Full-screen black overlay that fades in on scene start and out before loading.</summary>
    public class ScreenFader : MonoBehaviour
    {
        public static ScreenFader Instance { get; private set; }

        [SerializeField] CanvasGroup group;
        [SerializeField] float fadeInTime = 0.6f;

        void Awake()
        {
            Instance = this;
            group.alpha = 1f;
            group.blocksRaycasts = true;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        IEnumerator Start()
        {
            yield return Fade(1f, 0f, fadeInTime);
            group.blocksRaycasts = false;
        }

        public IEnumerator FadeOut(float duration)
        {
            group.blocksRaycasts = true;
            yield return Fade(group.alpha, 1f, duration);
        }

        IEnumerator Fade(float from, float to, float duration)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, duration))
            {
                group.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            group.alpha = to;
        }
    }
}
