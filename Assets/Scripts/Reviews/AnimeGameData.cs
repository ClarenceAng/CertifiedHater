using UnityEngine;

namespace CertifiedHater
{
    /// <summary>A fictional anime game listed on MySmallAnimeList.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Anime Game", fileName = "AnimeGame")]
    public class AnimeGameData : ScriptableObject
    {
        public string title = "Anime RPG: Eternal Waifu";
        public string genre = "RPG";
        public string studio = "Studio Placeholder";
        [TextArea(2, 5)] public string description = "";
        [Tooltip("Fictional community rating out of 10.")]
        [Range(0f, 10f)] public float communityRating = 8.5f;
        public int communityMembers = 120000;
        public Sprite cover;
        public Color accentColor = new Color(1f, 0.3f, 0.55f);
        [Tooltip("Keypresses needed to finish the review (before the day multiplier).")]
        public int requiredProgress = 100;
        [Tooltip("Game-specific roasts mixed into the generated review. {title} and {studio} are replaced ({TITLE} gives caps).")]
        [TextArea] public string[] signatureRoasts = new string[0];
    }
}
