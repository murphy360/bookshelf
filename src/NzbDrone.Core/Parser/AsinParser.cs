using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace NzbDrone.Core.Parser
{
    public static class AsinParser
    {
        // Amazon ASINs are ten characters: "B0" and eight letters or digits,
        // or an ISBN-10 for books that have one.
        private static readonly Regex AsinRegex = new Regex(@"^(?:B0[0-9A-Z]{8}|[0-9]{9}[0-9X])$", RegexOptions.Compiled);

        // An ASIN in square brackets, as Libation names folders and files: "Title [B0036NQ9Z8]".
        private static readonly Regex BracketRegex = new Regex(@"\[\s*(?<asin>[0-9A-Za-z]{10})\s*\]", RegexOptions.Compiled);

        public static string Normalize(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var asin = value.Trim().ToUpperInvariant();

            return AsinRegex.IsMatch(asin) ? asin : null;
        }

        public static string ParseFromName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return null;
            }

            var asins = BracketRegex.Matches(name)
                .Select(m => Normalize(m.Groups["asin"].Value))
                .Where(x => x != null)
                .Distinct()
                .ToList();

            // More than one candidate is ambiguous
            return asins.Count == 1 ? asins[0] : null;
        }

        public static string ParseFromPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            return ParseFromName(Path.GetFileNameWithoutExtension(path)) ??
                ParseFromName(Path.GetFileName(Path.GetDirectoryName(path)));
        }
    }
}
