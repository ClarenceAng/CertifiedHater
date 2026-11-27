using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>
    /// A reply option in an argument. Deliberately unlabelled: the player has to read the opponent
    /// and work out which kind of reply will land (the style is hidden).
    /// </summary>
    public class ResponseButtonUI : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] TMP_Text label;
        [SerializeField] TMP_Text styleTag;
        [SerializeField] Image styleBar;

        static readonly Color PlayerAccent = new Color(1f, 0.32f, 0.55f);

        int index;
        Action<int> onClick;

        void Awake()
        {
            button.onClick.AddListener(() => onClick?.Invoke(index));
        }

        public void Bind(ArgumentResponse r, int idx, Action<int> click)
        {
            index = idx;
            onClick = click;
            var am = ArgumentManager.Instance;
            string title = am != null && am.Current != null ? am.Current.gameTitle : null;
            label.text = Censor.Apply(TextTokens.Fill(r.text, title));
            var neutral = new Color(0.6f, 0.63f, 0.72f);
            styleTag.text = $"REPLY {idx + 1}  <color=#9AA0AE>+{r.timeCostMinutes} min</color>";
            styleTag.color = neutral;
            if (styleBar != null) styleBar.color = PlayerAccent;
        }
    }
}
