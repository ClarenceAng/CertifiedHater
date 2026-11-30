using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace CertifiedHater
{
    /// <summary>
    /// Safety net for actual curse words: replaces them with asterisks, keeping the first letter ("d***").
    /// Only whole words (plus common endings like -s, -ed, -ing) match, so "class" or "hello" are never touched.
    /// Mild insults (moron, dumb, idiot...) are deliberately not in the list.
    /// </summary>
    public static class Censor
    {
        static Regex pattern;

        public static void SetWords(IEnumerable<string> words)
        {
            var escaped = new List<string>();
            foreach (var w in words)
                if (!string.IsNullOrWhiteSpace(w)) escaped.Add(Regex.Escape(w.Trim()));
            pattern = escaped.Count > 0
                ? new Regex(@"\b(?:" + string.Join("|", escaped) + @")(?:s|es|ed|er|ers|ing|y)?\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)
                : null;
        }

        public static string Apply(string text)
        {
            if (pattern == null || string.IsNullOrEmpty(text)) return text;
            return pattern.Replace(text, m => m.Value.Length <= 1 ? "*" : m.Value[0] + new string('*', m.Value.Length - 1));
        }
    }
}
