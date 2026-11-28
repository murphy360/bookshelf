using NLog;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;

namespace NzbDrone.Core.Books.Calibre
{
    // Applies the "Language Aliases" setting to language mapping at start-up and whenever
    // settings are saved
    public class LanguageAliasService : IHandle<ApplicationStartedEvent>, IHandle<ConfigSavedEvent>
    {
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public LanguageAliasService(IConfigService configService, Logger logger)
        {
            _configService = configService;
            _logger = logger;
        }

        public void Handle(ApplicationStartedEvent message)
        {
            Apply();
        }

        public void Handle(ConfigSavedEvent message)
        {
            Apply();
        }

        private void Apply()
        {
            var aliases = LanguageAliasParser.Parse(_configService.LanguageAliases, out var invalidLines);

            foreach (var line in invalidLines)
            {
                _logger.Warn("Ignoring language alias '{0}': expected 'label = code' with an ISO 639-3 code", line);
            }

            Extensions.SetLanguageAliasOverrides(aliases);
        }
    }
}
