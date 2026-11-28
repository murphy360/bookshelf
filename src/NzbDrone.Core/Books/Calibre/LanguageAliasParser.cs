using System.Collections.Generic;
using System.Text.RegularExpressions;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Books.Calibre
{
    // Parses the "Language Aliases" setting: one "label = code" per line, the code an ISO 639-3
    // code. Blank lines, lines starting with '#' and lines without a label or a known code are
    // ignored; for a label given twice the last line wins.
    public static class LanguageAliasParser
    {
        public const int MaxLabelLength = 200;

        private static readonly Regex WhitespaceRegex = new (@"\s+", RegexOptions.Compiled);

        public static Dictionary<string, string> Parse(string text)
        {
            return Parse(text, out _);
        }

        public static Dictionary<string, string> Parse(string text, out List<string> invalidLines)
        {
            var aliases = new Dictionary<string, string>();
            invalidLines = new List<string>();

            if (text.IsNullOrWhiteSpace())
            {
                return aliases;
            }

            foreach (var rawLine in text.Split('\n'))
            {
                var line = rawLine.Trim();

                if (line.IsNullOrWhiteSpace() || line.StartsWith('#'))
                {
                    continue;
                }

                var separator = line.LastIndexOf('=');
                var label = separator > 0 ? WhitespaceRegex.Replace(line.Substring(0, separator).Trim().ToLowerInvariant(), " ") : null;
                var code = separator > 0 ? line.Substring(separator + 1).Trim().ToLowerInvariant() : null;

                if (label.IsNullOrWhiteSpace() || label.Length > MaxLabelLength || code.IsNullOrWhiteSpace() || !Extensions.KnownLanguages.Contains(code))
                {
                    invalidLines.Add(line);
                    continue;
                }

                aliases[label] = code;
            }

            return aliases;
        }
    }
}
