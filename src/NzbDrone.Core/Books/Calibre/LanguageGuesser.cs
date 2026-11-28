using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace NzbDrone.Core.Books.Calibre
{
    // A small guess at the language of an edition from its title and description, for editions
    // whose metadata names no language. It knows a handful of common languages by their most
    // frequent short words, and a few more by their script. It returns an ISO 639-3 code, or
    // null when the text is too short or too mixed to tell.
    public static class LanguageGuesser
    {
        private const double MinScore = 2.0;
        private const double MinLead = 1.5;
        private const double MinScriptShare = 0.5;

        private static readonly Dictionary<string, string[]> StopWords = new ()
        {
            { "eng", new[] { "the", "and", "of", "to", "is", "that", "with", "for", "his", "her", "he", "she", "was", "are", "this", "from", "by", "be", "has", "have", "it", "they", "their", "who", "will", "when", "what", "into", "but", "not", "one", "an" } },
            { "spa", new[] { "el", "la", "los", "las", "del", "que", "y", "en", "un", "una", "por", "con", "para", "es", "su", "sus", "se", "al", "lo", "como", "más", "pero", "sobre", "este", "esta", "ha", "muy", "cuando" } },
            { "fra", new[] { "le", "la", "les", "des", "du", "et", "est", "un", "une", "que", "qui", "dans", "pour", "pas", "sur", "au", "aux", "avec", "il", "elle", "son", "sa", "ses", "ce", "cette", "plus", "mais", "ne", "nous" } },
            { "deu", new[] { "der", "die", "das", "und", "ist", "nicht", "ein", "eine", "mit", "sich", "auf", "für", "dem", "den", "des", "von", "zu", "im", "auch", "sie", "er", "es", "wird", "nach", "aus", "bei", "einen", "wie" } },
            { "ita", new[] { "il", "la", "gli", "di", "che", "è", "e", "della", "delle", "dei", "degli", "nel", "nella", "per", "con", "un", "una", "non", "si", "sono", "alla", "del", "al", "lo", "ma", "più", "anche", "suo", "sua" } },
            { "por", new[] { "o", "os", "as", "de", "que", "e", "do", "da", "dos", "das", "em", "um", "uma", "não", "com", "para", "se", "na", "no", "ao", "mais", "mas", "seu", "sua", "é", "pelo", "pela" } },
            { "nld", new[] { "de", "het", "een", "en", "van", "is", "dat", "op", "te", "zijn", "met", "voor", "niet", "aan", "hij", "zij", "ze", "er", "maar", "ook", "als", "bij", "naar", "wordt", "door", "uit", "om" } },
            { "cat", new[] { "el", "els", "la", "les", "de", "i", "que", "en", "un", "una", "del", "per", "amb", "és", "al", "als", "no", "es", "seu", "seva", "però", "més", "aquest", "aquesta" } },
            { "swe", new[] { "och", "att", "det", "som", "en", "är", "på", "för", "med", "inte", "av", "till", "den", "har", "de", "om", "ett", "han", "hon", "men", "var", "jag", "sig", "från" } },
            { "dan", new[] { "og", "at", "det", "som", "en", "er", "på", "for", "med", "ikke", "af", "til", "den", "har", "de", "et", "han", "hun", "men", "var", "jeg", "sig", "fra" } },
            { "nob", new[] { "og", "at", "det", "som", "en", "er", "på", "for", "med", "ikke", "av", "til", "den", "har", "de", "et", "han", "hun", "men", "var", "jeg", "seg", "fra" } },
            { "pol", new[] { "i", "w", "na", "z", "się", "że", "do", "nie", "jest", "to", "jak", "ale", "po", "od", "za", "przez", "jego", "jej", "dla", "oraz", "który", "która", "które" } },
            { "rus", new[] { "и", "в", "не", "на", "что", "с", "он", "как", "по", "это", "она", "к", "но", "из", "его", "у", "за", "от", "о", "так", "же", "все", "был", "была" } },
            { "ukr", new[] { "і", "в", "не", "на", "що", "з", "він", "як", "до", "це", "вона", "та", "але", "із", "його", "у", "за", "від", "про", "так", "же", "всі", "був", "була" } }
        };

        // Each word scores 1 / (the number of languages that use it), so shared words count for little
        private static readonly Dictionary<string, Dictionary<string, double>> WordWeights = BuildWeights();

        public static string Guess(string title, string description)
        {
            var text = $"{title} {description}";

            var script = GuessByScript(text);
            if (script != null)
            {
                return script;
            }

            var scores = new Dictionary<string, double>();

            foreach (var word in Words(text))
            {
                if (!WordWeights.TryGetValue(word, out var languages))
                {
                    continue;
                }

                foreach (var language in languages)
                {
                    scores[language.Key] = scores.GetValueOrDefault(language.Key) + language.Value;
                }
            }

            var ranked = scores.OrderByDescending(x => x.Value).ToList();

            if (!ranked.Any() || ranked[0].Value < MinScore)
            {
                return null;
            }

            if (ranked.Count > 1 && ranked[0].Value < ranked[1].Value * MinLead)
            {
                return null;
            }

            return ranked[0].Key;
        }

        private static Dictionary<string, Dictionary<string, double>> BuildWeights()
        {
            var languagesByWord = StopWords
                .SelectMany(x => x.Value.Distinct().Select(word => (word, language: x.Key)))
                .GroupBy(x => x.word)
                .ToDictionary(x => x.Key, x => x.Select(y => y.language).ToList());

            return languagesByWord.ToDictionary(
                x => x.Key,
                x => x.Value.ToDictionary(language => language, _ => 1.0 / x.Value.Count));
        }

        private static IEnumerable<string> Words(string text)
        {
            var word = new StringBuilder();

            foreach (var c in text.ToLowerInvariant().Normalize(NormalizationForm.FormC))
            {
                if (char.IsLetter(c))
                {
                    word.Append(c);
                }
                else if (word.Length > 0)
                {
                    yield return word.ToString();
                    word.Clear();
                }
            }

            if (word.Length > 0)
            {
                yield return word.ToString();
            }
        }

        // Scripts that point at one language. Cyrillic, Arabic and Latin are left to the word lists.
        private static string GuessByScript(string text)
        {
            var letters = 0;
            var counts = new Dictionary<string, int>();

            foreach (var c in text)
            {
                if (!char.IsLetter(c))
                {
                    continue;
                }

                letters++;

                var language = ScriptLanguage(c);
                if (language != null)
                {
                    counts[language] = counts.GetValueOrDefault(language) + 1;
                }
            }

            if (letters == 0 || !counts.Any())
            {
                return null;
            }

            // Kana means Japanese even when most of the text is in kanji
            if (counts.ContainsKey("jpn"))
            {
                counts["jpn"] += counts.GetValueOrDefault("zho");
                counts.Remove("zho");
            }

            var best = counts.OrderByDescending(x => x.Value).First();

            return best.Value >= letters * MinScriptShare ? best.Key : null;
        }

        private static string ScriptLanguage(char c)
        {
            return c switch
            {
                >= 'Ͱ' and <= 'Ͽ' => "ell",
                >= 'ἀ' and <= '῿' => "ell",
                >= '֐' and <= '׿' => "heb",
                >= '԰' and <= '֏' => "hye",
                >= 'Ⴀ' and <= 'ჿ' => "kat",
                >= '฀' and <= '๿' => "tha",
                >= '぀' and <= 'ヿ' => "jpn",
                >= 'ᄀ' and <= 'ᇿ' => "kor",
                >= '가' and <= '힯' => "kor",
                >= '一' and <= '鿿' => "zho",
                _ => null
            };
        }
    }
}
