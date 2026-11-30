using UnityEngine;

namespace CertifiedHater
{
    /// <summary>One stranger who picks a fight with the player's review, and everything they say.</summary>
    [CreateAssetMenu(menuName = "Certified Hater/Argument Scenario", fileName = "Argument")]
    public class ArgumentScenario : ScriptableObject
    {
        public string opponentName = "WaifuDefender99";
        public Color avatarColor = new Color(0.4f, 0.6f, 1f);
        [Tooltip("Hidden: replies of this style hit much harder against this person.")]
        public ResponseStyle weakTo = ResponseStyle.Sarcastic;
        [Tooltip("Hidden: replies of this style backfire against this person.")]
        public ResponseStyle resists = ResponseStyle.Aggressive;
        [Tooltip("{game} (or {title}) is replaced with the reviewed game's title; {GAME} gives it in caps.")]
        [TextArea] public string openingLine = "You gave {game} a 2/10? Have you even played the game?";
        [Tooltip("Level 2+: the stranger insults the player.")]
        [TextArea] public string[] insultLines = new string[0];
        [Tooltip("Said when the player is clearly winning.")]
        [TextArea] public string[] copeLines = new string[0];
        [Tooltip("Said when the stranger is winning.")]
        [TextArea] public string[] smugLines = new string[0];
        [Tooltip("Said when the thread is even: they keep arguing.")]
        [TextArea] public string[] pushLines = new string[0];
        [Tooltip("Second message when they double-post.")]
        [TextArea] public string[] followUpLines = new string[0];
        [Tooltip("Said when they bump the thread after winning a round.")]
        [TextArea] public string[] rematchLines = new string[0];
        [Tooltip("Final line when the player wins.")]
        [TextArea] public string rageQuitLine = "whatever. this site is dead anyway. *logs off*";
        [Tooltip("Final line when the player loses.")]
        [TextArea] public string victoryLine = "ratio. imagine losing an argument about {game}.";
    }
}
