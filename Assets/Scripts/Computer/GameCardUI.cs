using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>One game entry in the MySmallAnimeList browser.</summary>
    public class GameCardUI : MonoBehaviour
    {
        [SerializeField] Image cover;
        [SerializeField] Image accentBar;
        [SerializeField] TMP_Text titleText;
        [SerializeField] TMP_Text genreText;
        [SerializeField] TMP_Text ratingText;
        [SerializeField] TMP_Text detailText;
        [SerializeField] TMP_Text statusText;
        [SerializeField] Button button;
        [SerializeField] TMP_Text buttonLabel;

        int index;
        Action<int> onClick;

        void Awake()
        {
            button.onClick.AddListener(() => onClick?.Invoke(index));
        }

        public void Bind(ReviewState state, int idx, bool isActive, Action<int> click)
        {
            index = idx;
            onClick = click;
            var g = state.game;
            if (cover != null)
            {
                cover.sprite = g.cover;
                cover.color = g.cover != null ? Color.white : g.accentColor;
            }
            if (accentBar != null) accentBar.color = g.accentColor;
            titleText.text = g.title;
            genreText.text = $"{g.genre}  |  {g.studio}";
            ratingText.text = $"<color=#FFD54A>Score {g.communityRating:0.00}</color>  <size=80%><color=#9AA0AE>{g.communityMembers:N0} members</color></size>";
            detailText.text = $"Review length needed: {state.required} keystrokes";

            if (state.submitted)
            {
                statusText.text = $"<color=#5CE08A>REVIEWED - you gave it {state.givenScore}/10</color>";
                buttonLabel.text = "DONE";
                button.interactable = false;
            }
            else if (isActive)
            {
                statusText.text = $"<color=#FF5C8A>IN PROGRESS - {Mathf.RoundToInt(state.Normalized * 100f)}%</color>";
                buttonLabel.text = "CONTINUE";
                button.interactable = true;
            }
            else
            {
                statusText.text = state.started
                    ? $"<color=#FFB347>DRAFT - {Mathf.RoundToInt(state.Normalized * 100f)}%</color>"
                    : "<color=#9AA0AE>NOT REVIEWED YET</color>";
                buttonLabel.text = state.started ? "RESUME" : "WRITE REVIEW";
                button.interactable = true;
            }
        }
    }
}
