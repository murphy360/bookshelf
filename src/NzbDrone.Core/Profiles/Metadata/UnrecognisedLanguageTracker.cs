using System;
using System.Collections.Generic;
using System.Linq;
using NzbDrone.Common.Extensions;

namespace NzbDrone.Core.Profiles.Metadata
{
    public interface IUnrecognisedLanguageTracker
    {
        void Record(string language, string foreignEditionId);
        Dictionary<string, int> GetCounts();
    }

    // Edition languages that a metadata profile dropped because they map to no language code.
    // Dropped editions are never stored, so the Editions table cannot show them. Kept in memory
    // since start-up, counted once per edition, and capped so a large library cannot grow it.
    public class UnrecognisedLanguageTracker : IUnrecognisedLanguageTracker
    {
        public const int MaxEditions = 10000;

        private readonly object _lock = new ();
        private readonly Dictionary<string, HashSet<string>> _editions = new (StringComparer.OrdinalIgnoreCase);
        private int _count;

        public void Record(string language, string foreignEditionId)
        {
            if (language.IsNullOrWhiteSpace() || foreignEditionId.IsNullOrWhiteSpace())
            {
                return;
            }

            lock (_lock)
            {
                if (_count >= MaxEditions)
                {
                    return;
                }

                var label = language.Trim();

                if (!_editions.TryGetValue(label, out var editions))
                {
                    editions = new HashSet<string>();
                    _editions[label] = editions;
                }

                if (editions.Add(foreignEditionId))
                {
                    _count++;
                }
            }
        }

        public Dictionary<string, int> GetCounts()
        {
            lock (_lock)
            {
                return _editions.ToDictionary(x => x.Key, x => x.Value.Count, StringComparer.OrdinalIgnoreCase);
            }
        }
    }
}
