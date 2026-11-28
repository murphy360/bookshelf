using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Profiles.Metadata;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class UnrecognisedEditionLanguageCheckFixture : CoreTest<UnrecognisedEditionLanguageCheck>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("UnrecognisedEditionLanguagesHealthCheckMessage"))
                  .Returns("Unrecognised edition languages: {0}");

            Mocker.GetMock<ILocalizationService>()
                  .Setup(s => s.GetLocalizedString("UnrecognisedEditionLanguagesMore"))
                  .Returns("and {0} more");

            GivenStored(new Dictionary<string, int>());
            GivenDropped(new Dictionary<string, int>());
        }

        private void GivenStored(Dictionary<string, int> counts)
        {
            Mocker.GetMock<IEditionService>().Setup(s => s.GetLanguageCounts()).Returns(counts);
        }

        private void GivenDropped(Dictionary<string, int> counts)
        {
            Mocker.GetMock<IUnrecognisedLanguageTracker>().Setup(s => s.GetCounts()).Returns(counts);
        }

        [Test]
        public void should_be_ok_when_there_are_no_editions()
        {
            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_be_ok_when_every_language_is_recognised()
        {
            GivenStored(new Dictionary<string, int>
            {
                { "eng", 4914 },
                { "Dutch; Flemish", 244 },
                { "Greek, Modern (1453-)", 30 },
                { "Catalan; Valencian", 9 },
                { "Bokmål, Norwegian; Norwegian Bokmål", 4 },
                { "Asturian; Bable; Leonese; Asturleonese", 1 },
                { "Adyghe; Adygei", 1 },
                { "  ", 3 }
            });

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_list_unrecognised_languages_with_counts()
        {
            GivenStored(new Dictionary<string, int> { { "eng", 10 }, { "Algonquian languages", 1 } });

            var result = Subject.Check();

            result.ShouldBeNotice("Unrecognised edition languages: \"Algonquian languages\" (1)");
            result.WikiUrl.FullUri.Should().Be(UnrecognisedEditionLanguageCheck.HelpUrl);
        }

        [Test]
        public void should_add_dropped_editions_to_stored_ones()
        {
            GivenStored(new Dictionary<string, int> { { "Algonquian languages", 1 } });
            GivenDropped(new Dictionary<string, int> { { "algonquian languages", 2 }, { "Elvish", 4 }, { "English", 5 } });

            var result = Subject.Check();

            result.ShouldBeNotice("\"Elvish\" (4), \"Algonquian languages\" (3)");
            result.Message.Should().NotContain("English");
        }

        [Test]
        public void should_list_the_ten_most_common_then_the_rest_as_a_count()
        {
            GivenStored(Enumerable.Range(1, 13).ToDictionary(x => $"Unknown {x:00}", x => x));

            var message = Subject.Check().Message;

            message.Should().StartWith("Unrecognised edition languages: \"Unknown 13\" (13), \"Unknown 12\" (12)");
            message.Should().Contain("\"Unknown 04\" (4) and 3 more");
            message.Should().NotContain("Unknown 03");
        }

        [Test]
        public void should_shorten_very_long_labels()
        {
            GivenStored(new Dictionary<string, int> { { new string('x', 500), 1 } });

            Subject.Check().Message.Length.Should().BeLessThan(150);
        }
    }
}
