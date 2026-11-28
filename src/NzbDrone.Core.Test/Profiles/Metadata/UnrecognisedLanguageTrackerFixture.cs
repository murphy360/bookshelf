using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Profiles.Metadata;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Profiles.Metadata
{
    [TestFixture]
    public class UnrecognisedLanguageTrackerFixture : CoreTest<UnrecognisedLanguageTracker>
    {
        [Test]
        public void should_count_each_edition_once()
        {
            Subject.Record("Elvish", "1");
            Subject.Record("Elvish", "1");
            Subject.Record(" elvish ", "2");
            Subject.Record("Klingon", "3");

            var counts = Subject.GetCounts();

            counts.Should().HaveCount(2);
            counts["Elvish"].Should().Be(2);
            counts["klingon"].Should().Be(1);
        }

        [TestCase(null, "1")]
        [TestCase("", "1")]
        [TestCase("  ", "1")]
        [TestCase("Elvish", null)]
        [TestCase("Elvish", "")]
        public void should_ignore_empty_values(string language, string foreignEditionId)
        {
            Subject.Record(language, foreignEditionId);

            Subject.GetCounts().Should().BeEmpty();
        }

        [Test]
        public void should_stop_recording_at_the_cap()
        {
            for (var i = 0; i < UnrecognisedLanguageTracker.MaxEditions + 10; i++)
            {
                Subject.Record($"Unknown {i % 3}", i.ToString());
            }

            Subject.Record("Another", "x");

            var counts = Subject.GetCounts();
            counts.Values.Should().BeEquivalentTo(new[] { 3334, 3333, 3333 });
            counts.Should().NotContainKey("Another");
        }
    }
}
