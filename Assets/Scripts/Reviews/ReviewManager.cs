using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Runtime state of one review on today's list.</summary>
    public class ReviewState
    {
        public AnimeGameData game;
        public int required;
        public float progress;
        public readonly StringBuilder text = new StringBuilder();
        public string pending = "";
        public int phraseCursor;
        public bool submitted;
        public int givenScore;
        public bool started;

        public float Normalized => required > 0 ? Mathf.Clamp01(progress / required) : 1f;
        public bool Ready => progress >= required;
    }

    /// <summary>
    /// The review-writing mechanic. Any keypress (whichever key) reveals more of a predetermined
    /// hate review and advances progress. Reviews are submitted once progress reaches the requirement.
    /// </summary>
    public class ReviewManager : MonoBehaviour
    {
        public static ReviewManager Instance { get; private set; }

        [SerializeField] ReviewPhraseSet phraseSet;
        [SerializeField] int maxStoredCharacters = 4000;

        readonly List<ReviewState> reviews = new List<ReviewState>();
        float boostMultiplier = 1f;
        float boostTimeLeft;

        public IReadOnlyList<ReviewState> Reviews => reviews;
        public int ActiveIndex { get; private set; } = -1;
        public ReviewState Active => ActiveIndex >= 0 && ActiveIndex < reviews.Count ? reviews[ActiveIndex] : null;
        /// <summary>True while a selected, unsubmitted review exists (the player is "writing a review").</summary>
        public bool IsWritingReview => Active != null && !Active.submitted;
        public int CompletedCount { get; private set; }
        public int RequiredCount { get; private set; }
        public bool AllComplete => RequiredCount > 0 && CompletedCount >= RequiredCount;
        public float TypingMultiplier => boostTimeLeft > 0f ? boostMultiplier : 1f;
        public float BoostTimeLeft => boostTimeLeft;

        /// <summary>Fatigue: while any task (distraction) is still pending, the player is too drained to type.</summary>
        public bool TooFatigued => DistractionManager.Instance != null && DistractionManager.Instance.Active.Count > 0;

        /// <summary>Someone replied to your review on the forum: no more reviewing until you win that argument.</summary>
        public bool BlockedByArgument => ArgumentManager.Instance != null && ArgumentManager.Instance.InArgument;

        /// <summary>True when keys currently do nothing: a pending task or an unwon forum argument.</summary>
        public bool TypingBlocked => TooFatigued || BlockedByArgument;

        /// <summary>Comma separated labels of the tasks blocking typing ("Throw trash, Drink Coke").</summary>
        public string PendingTasksText
        {
            get
            {
                var dm = DistractionManager.Instance;
                if (dm == null || dm.Active.Count == 0) return "";
                var sb = new StringBuilder();
                foreach (var a in dm.Active)
                {
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(a.definition.taskLabel);
                }
                return sb.ToString();
            }
        }

        public event Action OnReviewsChanged;
        public event Action<ReviewState> OnProgress;
        public event Action<ReviewState> OnReviewReady;
        public event Action<ReviewState> OnReviewSubmitted;
        public event Action OnAllReviewsComplete;

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void BeginDay(DayConfig day, int reviewsRequired)
        {
            reviews.Clear();
            ActiveIndex = -1;
            CompletedCount = 0;
            foreach (var g in day.games)
            {
                if (g == null) continue;
                reviews.Add(new ReviewState
                {
                    game = g,
                    required = Mathf.Max(10, Mathf.RoundToInt(g.requiredProgress * day.progressMultiplier))
                });
            }
            RequiredCount = Mathf.Min(reviewsRequired, reviews.Count);
            OnReviewsChanged?.Invoke();
        }

        void Update()
        {
            if (boostTimeLeft > 0f) boostTimeLeft -= Time.deltaTime;
            if (IsWritingReview && ComputerManager.Instance != null && ComputerManager.Instance.IsOpen
                && ComputerManager.Instance.CurrentApp == ComputerApp.Editor && GameManager.Instance != null && GameManager.Instance.IsPlaying)
            {
                if (ScoreManager.Instance != null) ScoreManager.Instance.Stats.secondsReviewing += Time.deltaTime;
            }
        }

        public void Select(int index)
        {
            if (index < 0 || index >= reviews.Count || reviews[index].submitted) return;
            ActiveIndex = index;
            OnReviewsChanged?.Invoke();
        }

        public void ApplyTypingBoost(float multiplier, float seconds)
        {
            boostMultiplier = Mathf.Max(1f, multiplier);
            boostTimeLeft = Mathf.Max(boostTimeLeft, seconds);
        }

        /// <summary>
        /// One valid keypress while the review editor is focused. The actual key is irrelevant.
        /// Returns false (no progress) when there is no review to write, the player is too fatigued,
        /// or a forum argument is still waiting to be won.
        /// </summary>
        public bool RegisterKeystroke()
        {
            var r = Active;
            if (r == null || r.submitted || TypingBlocked) return false;
            bool wasReady = r.Ready;
            r.started = true;

            int chars = Mathf.Max(1, Mathf.RoundToInt((phraseSet != null ? phraseSet.charactersPerKeypress : 4) * TypingMultiplier));
            for (int i = 0; i < chars; i++)
            {
                if (r.pending.Length == 0) r.pending = NextPhrase(r);
                r.text.Append(r.pending[0]);
                r.pending = r.pending.Substring(1);
            }
            if (r.text.Length > maxStoredCharacters) r.text.Remove(0, r.text.Length - maxStoredCharacters);

            r.progress += TypingMultiplier;
            ScoreManager.Instance?.Record(s => s.keyPresses++);
            OnProgress?.Invoke(r);

            if (!wasReady && r.Ready)
            {
                AudioManager.Play(SfxId.ReviewReady);
                NotificationManager.Show("REVIEW READY", $"Your review of {r.game.title} is hateful enough. Hit SUBMIT.", NotificationType.Success);
                OnReviewReady?.Invoke(r);
            }
            return true;
        }

        string NextPhrase(ReviewState r)
        {
            string phrase;
            bool shout = false;
            if (r.phraseCursor == 0 && phraseSet != null && phraseSet.openers.Length > 0)
            {
                phrase = Pick(phraseSet.openers);
            }
            else
            {
                bool heated = r.Normalized > 0.66f && phraseSet != null && phraseSet.heatedPhrases.Length > 0;
                bool signature = r.game.signatureRoasts.Length > 0 && r.phraseCursor % 3 == 1;
                if (signature) phrase = r.game.signatureRoasts[(r.phraseCursor / 3) % r.game.signatureRoasts.Length];
                else if (heated) phrase = Pick(phraseSet.heatedPhrases);
                else if (phraseSet != null && phraseSet.phrases.Length > 0) phrase = Pick(phraseSet.phrases);
                else phrase = "This game is absolute garbage.";
                shout = r.Normalized > 0.85f;
            }
            r.phraseCursor++;
            phrase = TextTokens.Fill(phrase, r.game.title, r.game.studio);
            if (shout) phrase = phrase.ToUpperInvariant();
            return phrase + (r.phraseCursor % 4 == 0 ? "\n\n" : " ");
        }

        static string Pick(string[] arr) => arr[UnityEngine.Random.Range(0, arr.Length)];

        public bool CanSubmit => Active != null && !Active.submitted && Active.Ready;

        public void SubmitActive()
        {
            if (!CanSubmit) return;
            var r = Active;
            r.submitted = true;
            r.givenScore = UnityEngine.Random.Range(0, 3);
            CompletedCount++;
            ActiveIndex = -1;

            var score = ScoreManager.Instance;
            if (score != null)
            {
                score.Record(s => s.reviewsCompleted++);
                score.AddScore(score.Scoring.reviewCompleted, "Review posted");
                score.ChangeReputation(3);
            }
            AudioManager.Play(SfxId.ReviewSubmit);
            NotificationManager.Show("REVIEW POSTED", $"{r.game.title}: {r.givenScore}/10. The community is seething.", NotificationType.Success);
            OnReviewSubmitted?.Invoke(r);

            if (AllComplete)
            {
                if (score != null) score.AddScore(score.Scoring.allReviewsBonus, "All reviews done");
                NotificationManager.Show("QUOTA COMPLETE", "All reviews posted! Keep trolling until midnight or sleep in your bed to end the day.", NotificationType.Success, 7f);
                OnAllReviewsComplete?.Invoke();
            }
            OnReviewsChanged?.Invoke();
        }
    }
}
