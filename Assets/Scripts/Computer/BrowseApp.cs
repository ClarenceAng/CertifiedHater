using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>MySmallAnimeList front page: today's games to review.</summary>
    public class BrowseApp : MonoBehaviour
    {
        [SerializeField] RectTransform cardContainer;
        [SerializeField] GameCardUI cardPrefab;
        [SerializeField] TMP_Text headerText;
        [SerializeField] TMP_Text quotaText;

        readonly List<GameCardUI> cards = new List<GameCardUI>();

        void OnEnable()
        {
            if (ReviewManager.Instance != null) ReviewManager.Instance.OnReviewsChanged += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            if (ReviewManager.Instance != null) ReviewManager.Instance.OnReviewsChanged -= Refresh;
        }

        void Refresh()
        {
            var rm = ReviewManager.Instance;
            if (rm == null) return;
            while (cards.Count < rm.Reviews.Count)
                cards.Add(Instantiate(cardPrefab, cardContainer));
            for (int i = 0; i < cards.Count; i++)
            {
                bool used = i < rm.Reviews.Count;
                cards[i].gameObject.SetActive(used);
                if (used) cards[i].Bind(rm.Reviews[i], i, i == rm.ActiveIndex, OnCardClicked);
            }

            if (headerText != null)
            {
                var gm = GameManager.Instance;
                string day = gm != null ? $"Day {gm.DayIndex + 1} ({gm.Day.dayName})" : "Today";
                headerText.text = $"TODAY'S HIT LIST  <size=60%><color=#9AA0AE>{day}</color></size>";
            }
            if (quotaText != null)
                quotaText.text = rm.AllComplete
                    ? "<color=#5CE08A>Daily quota complete. You may now argue freely.</color>"
                    : $"Reviews posted: <b>{rm.CompletedCount}/{rm.RequiredCount}</b>   <color=#9AA0AE>Pick a game, then mash your keyboard.</color>";
        }

        void OnCardClicked(int index)
        {
            var rm = ReviewManager.Instance;
            if (rm == null) return;
            rm.Select(index);
            ComputerManager.Instance.ShowApp(ComputerApp.Editor);
        }
    }
}
