using System.IO;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.BookImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.BookImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateAsinFromPathFixture : CoreTest<AggregateAsinFromPath>
    {
        private LocalEdition GivenTracks(string folder, string asinFromTags, params string[] files)
        {
            var root = Path.Combine(@"C:\audiobooks".AsOsAgnostic(), folder);

            var tracks = files.Select(x => new LocalBook
            {
                Path = Path.Combine(root, x),
                FileTrackInfo = new ParsedTrackInfo { Asin = asinFromTags }
            }).ToList();

            return new LocalEdition(tracks);
        }

        [Test]
        public void should_take_asin_from_folder_name()
        {
            var release = GivenTracks("A Storm of Swords [B0036NQ9Z8]", null, "Part 1.mp3", "Part 2.mp3");

            Subject.Aggregate(release, false);

            release.LocalBooks.Select(x => x.FileTrackInfo.Asin).Should().OnlyContain(x => x == "B0036NQ9Z8");
        }

        [Test]
        public void should_take_asin_from_file_name()
        {
            var release = GivenTracks("A Storm of Swords", null, "A Storm of Swords [B0036NQ9Z8].m4b");

            Subject.Aggregate(release, false);

            release.LocalBooks[0].FileTrackInfo.Asin.Should().Be("B0036NQ9Z8");
        }

        [Test]
        public void should_keep_asin_from_tags()
        {
            var release = GivenTracks("A Storm of Swords [B0036NQ9Z8]", "B00AAAAAAA", "A Storm of Swords.m4b");

            Subject.Aggregate(release, false);

            release.LocalBooks[0].FileTrackInfo.Asin.Should().Be("B00AAAAAAA");
        }

        [Test]
        public void should_leave_asin_empty_without_one_in_path()
        {
            var release = GivenTracks("A Storm of Swords (2004)", null, "A Storm of Swords [Unabridged].m4b");

            Subject.Aggregate(release, false);

            release.LocalBooks[0].FileTrackInfo.Asin.Should().BeNull();
        }
    }
}
