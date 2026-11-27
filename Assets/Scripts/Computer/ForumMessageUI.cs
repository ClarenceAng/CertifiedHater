using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CertifiedHater
{
    /// <summary>A single post in a forum thread or feed.</summary>
    public class ForumMessageUI : MonoBehaviour
    {
        [SerializeField] Image background;
        [SerializeField] Image avatar;
        [SerializeField] TMP_Text avatarInitial;
        [SerializeField] TMP_Text authorText;
        [SerializeField] TMP_Text bodyText;

        public void Bind(ForumMessage m)
        {
            avatar.color = m.color;
            avatarInitial.text = string.IsNullOrEmpty(m.author) ? "?" : m.author.Substring(0, 1).ToUpperInvariant();
            authorText.text = m.author;
            authorText.color = m.color;
            bodyText.text = m.text;
            switch (m.kind)
            {
                case ForumMessageKind.Player: background.color = new Color(0.32f, 0.12f, 0.22f, 0.95f); break;
                case ForumMessageKind.System: background.color = new Color(0.3f, 0.24f, 0.06f, 0.95f); break;
                case ForumMessageKind.Crowd: background.color = new Color(0.13f, 0.15f, 0.22f, 0.95f); break;
                default: background.color = new Color(0.15f, 0.17f, 0.26f, 0.95f); break;
            }
        }
    }
}
