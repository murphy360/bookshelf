using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Books;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Books.Events;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Profiles.Metadata;

namespace NzbDrone.Core.HealthCheck.Checks
{
    // Edition languages that map to no ISO 639-3 code. A profile that lists languages drops
    // such editions, so each label here is a candidate for a language alias.
    [CheckOn(typeof(AuthorRefreshCompleteEvent))]
    [CheckOn(typeof(AuthorDeletedEvent))]
    [CheckOn(typeof(ConfigSavedEvent))]
    public class UnrecognisedEditionLanguageCheck : HealthCheckBase
    {
        public const string HelpUrl = "https://github.com/pennydreadful/bookshelf/blob/develop/src/NzbDrone.Core/Books/Calibre/Languages/language_aliases.json";

        private const int MaxListed = 10;
        private const int MaxLabelLength = 60;

        private readonly IEditionService _editionService;
        private readonly IUnrecognisedLanguageTracker _unrecognisedLanguages;

        public UnrecognisedEditionLanguageCheck(IEditionService editionService, IUnrecognisedLanguageTracker unrecognisedLanguages, ILocalizationService localizationService)
            : base(localizationService)
        {
            _editionService = editionService;
            _unrecognisedLanguages = unrecognisedLanguages;
        }

        public override HealthCheck Check()
        {
            // Stored editions (one grouped query) and editions profiles dropped since start-up
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (var language in _editionService.GetLanguageCounts().Concat(_unrecognisedLanguages.GetCounts()))
            {
                var label = language.Key?.Trim();

                if (label.IsNullOrWhiteSpace() || label.CanonicalizeLanguage() != null)
                {
                    continue;
                }

                counts[label] = counts.GetValueOrDefault(label) + language.Value;
            }

            if (counts.Count == 0)
            {
                return new HealthCheck(GetType());
            }

            var languages = string.Join(", ", counts
                .OrderByDescending(x => x.Value)
                .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
                .Take(MaxListed)
                .Select(x => $"\"{Shorten(x.Key)}\" ({x.Value})"));

            if (counts.Count > MaxListed)
            {
                languages += " " + string.Format(_localizationService.GetLocalizedString("UnrecognisedEditionLanguagesMore"), counts.Count - MaxListed);
            }

            return new HealthCheck(GetType(),
                HealthCheckResult.Notice,
                string.Format(_localizationService.GetLocalizedString("UnrecognisedEditionLanguagesHealthCheckMessage"), languages),
                HelpUrl);
        }

        private static string Shorten(string label)
        {
            return label.Length > MaxLabelLength ? label.Substring(0, MaxLabelLength) + "..." : label;
        }
    }
}
