using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

namespace CertifiedHater
{
    /// <summary>
    /// Fills {placeholders} in content text (review phrases, forum lines, notifications).
    /// Matching ignores case, and the value follows the token's case: {title} gives "Eternal Waifu",
    /// {TITLE} gives "ETERNAL WAIFU". {game} and {title} mean the same thing.
    /// A token nobody provides a value for never reaches the screen in brackets: it falls back to a
    /// sensible default and logs a warning once, so the content can be fixed.
    /// </summary>
    public static class TextTokens
    {
        /// <summary>Every token content may use.</summary>
        public static readonly string[] Known = { "title", "game", "studio", "user" };

        static readonly Regex Token = new Regex(@"\{([A-Za-z_]+)\}", RegexOptions.Compiled);
        static readonly HashSet<string> warned = new HashSet<string>();

        public static string Fill(string text, string title = null, string studio = null, string user = null)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            return Token.Replace(text, m =>
            {
                string key = m.Groups[1].Value;
                string value = Resolve(key.ToLowerInvariant(), title, studio, user);
                bool shouted = key.Length > 1 && key == key.ToUpperInvariant();
                return shouted ? value.ToUpperInvariant() : value;
            });
        }

        /// <summary>True if every {token} in the text is one of <see cref="Known"/> (any case).</summary>
        public static bool OnlyKnownTokens(string text, out string unknown)
        {
            unknown = null;
            if (string.IsNullOrEmpty(text)) return true;
            foreach (Match m in Token.Matches(text))
            {
                if (System.Array.IndexOf(Known, m.Groups[1].Value.ToLowerInvariant()) < 0)
                {
                    unknown = m.Value;
                    return false;
                }
            }
            return true;
        }

        static string Resolve(string key, string title, string studio, string user)
        {
            switch (key)
            {
                case "title":
                case "game":
                    return string.IsNullOrEmpty(title) ? CurrentTitle() : title;
                case "studio":
                    return string.IsNullOrEmpty(studio) ? CurrentStudio() : studio;
                case "user":
                    return string.IsNullOrEmpty(user) ? "someone" : user;
                default:
                    if (warned.Add(key)) Debug.LogWarning($"[CertifiedHater] Unknown text placeholder {{{key}}}: shown as plain text.");
                    return key.Replace('_', ' ');
            }
        }

        static string CurrentTitle()
        {
            var r = ReviewManager.Instance != null ? ReviewManager.Instance.Active : null;
            return r != null && r.game != null && !string.IsNullOrEmpty(r.game.title) ? r.game.title : "this game";
        }

        static string CurrentStudio()
        {
            var r = ReviewManager.Instance != null ? ReviewManager.Instance.Active : null;
            return r != null && r.game != null && !string.IsNullOrEmpty(r.game.studio) ? r.game.studio : "the studio";
        }
    }
}
