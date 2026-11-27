using UnityEngine;

namespace CertifiedHater
{
    /// <summary>Generic hate phrases the "typing" mechanic produces regardless of the key pressed.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Review Phrase Set", fileName = "ReviewPhrases")]
    public class ReviewPhraseSet : ScriptableObject
    {
        [TextArea] public string[] openers = new string[0];
        [TextArea] public string[] phrases = new string[0];
        [Tooltip("Used once the review is two-thirds done; the hater is getting heated.")]
        [TextArea] public string[] heatedPhrases = new string[0];
        [Tooltip("Characters revealed per keypress.")]
        public int charactersPerKeypress = 4;
    }
}
