using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>The review editor: shows the generated review text, progress bar and submit button.</summary>
    public class ReviewEditorApp : MonoBehaviour
    {
        [SerializeField] Image cover;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text metaText;
        [SerializeField] TMP_Text descriptionText;
        [SerializeField] TMP_Text reviewText;
        [SerializeField] TMP_Text progressText;
        [SerializeField] TMP_Text statusText;
        [SerializeField] RectTransform progressFill;
        [SerializeField] Image progressFillImage;
        [SerializeField] Button submitButton;
        [SerializeField] Button backButton;
        [SerializeField] int visibleCharacters = 1400;

        float lastTypeTime = -10f;
        float shownProgress;

        void Awake()
        {
            submitButton.onClick.AddListener(Submit);
            backButton.onClick.AddListener(() => ComputerManager.Instance.ShowApp(ComputerApp.Browse));
        }

        void OnEnable()
        {
            var rm = ReviewManager.Instance;
            if (rm != null)
            {
                rm.OnProgress += HandleProgress;
                rm.OnReviewsChanged += Refresh;
            }
            shownProgress = rm != null && rm.Active != null ? rm.Active.Normalized : 0f;
            Refresh();
        }

        void OnDisable()
        {
            var rm = ReviewManager.Instance;
            if (rm == null) return;
            rm.OnProgress -= HandleProgress;
            rm.OnReviewsChanged -= Refresh;
        }

        void HandleProgress(ReviewState s)
        {
            lastTypeTime = Time.unscaledTime;
            UpdateText(s);
        }

        void Refresh()
        {
            var s = ReviewManager.Instance != null ? ReviewManager.Instance.Active : null;
            if (s == null) return;
            var g = s.game;
            if (cover != null)
            {
                cover.sprite = g.cover;
                cover.color = g.cover != null ? Color.white : g.accentColor;
            }
            titleText.text = g.title;
            metaText.text = $"{g.genre}  |  {g.studio}\n<color=#FFD54A>Community score {g.communityRating:0.00}</color>";
            descriptionText.text = g.description;
            UpdateText(s);
        }

        void UpdateText(ReviewState s)
        {
            string body = s.text.ToString();
            if (body.Length > visibleCharacters) body = "..." + body.Substring(body.Length - visibleCharacters);
            bool caret = Mathf.Repeat(Time.unscaledTime, 1f) < 0.55f;
            string empty = s.text.Length == 0 ? "<color=#5A6072>Start mashing ANY keys. Your keyboard knows what you mean.</color>" : "";
            reviewText.text = body + empty + (caret ? "<color=#FF5C8A>|</color>" : " ");
        }

        void Update()
        {
            var rm = ReviewManager.Instance;
            var s = rm != null ? rm.Active : null;
            if (s == null) return;

            shownProgress = Mathf.MoveTowards(shownProgress, s.Normalized, Time.unscaledDeltaTime * 2.5f);
            progressFill.anchorMax = new Vector2(shownProgress, 1f);
            progressText.text = $"{Mathf.FloorToInt(Mathf.Min(s.progress, s.required))} / {s.required}";
            if (progressFillImage != null)
                progressFillImage.color = s.Ready ? new Color(0.36f, 0.88f, 0.54f) : new Color(1f, 0.32f, 0.55f);

            bool typing = Time.unscaledTime - lastTypeTime < 0.4f;
            string boost = rm.TypingMultiplier > 1f ? $"  <color=#FFD54A>CAFFEINATED x{rm.TypingMultiplier:0.#} ({rm.BoostTimeLeft:0}s)</color>" : "";
            if (s.Ready) statusText.text = "<color=#5CE08A>Review is sufficiently hateful. SUBMIT IT.</color>" + boost;
            else if (rm.BlockedByArgument) statusText.text = "<color=#FF5C8A>SOMEONE REPLIED TO YOUR REVIEW. You can't focus until you win that argument. Open the Forum.</color>";
            else if (rm.TooFatigued) statusText.text = $"<color=#FF9F43>TOO FATIGUED TO TYPE. Do your tasks first: {rm.PendingTasksText}  [Esc] leave PC</color>";
            else if (typing) statusText.text = "<color=#FF5C8A>Typing furiously...</color>" + boost;
            else statusText.text = "<color=#9AA0AE>Waiting for your hot take... (press any keys)</color>" + boost;

            submitButton.interactable = rm.CanSubmit;

            caretTimer += Time.unscaledDeltaTime;
            if (caretTimer >= 0.25f)
            {
                caretTimer = 0f;
                UpdateText(s); // caret blink
            }
        }

        float caretTimer;

        void Submit()
        {
            var rm = ReviewManager.Instance;
            if (rm == null || !rm.CanSubmit) return;
            rm.SubmitActive();
            ComputerManager.Instance.ShowApp(ComputerApp.Browse);
        }
    }
}
