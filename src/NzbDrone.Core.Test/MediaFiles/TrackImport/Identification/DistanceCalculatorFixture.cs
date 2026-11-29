using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaFiles.BookImport.Identification;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.BookImport.Identification
{
    [TestFixture]
    public class DistanceCalculatorFixture : TestBase
    {
        private static List<LocalBook> GivenLocalBooks(string path, string asin)
        {
            return new List<LocalBook>
            {
                new LocalBook
                {
                    Path = path,
                    FileTrackInfo = new ParsedTrackInfo
                    {
                        Authors = new List<string> { "George R. R. Martin" },
                        BookTitle = "A Storm of Swords",
                        Asin = asin
                    }
                }
            };
        }

        private static Edition GivenEdition(string asin)
        {
            var book = new Book
            {
                AuthorMetadata = new AuthorMetadata { Name = "George R. R. Martin" },
                SeriesLinks = new List<SeriesBookLink>()
            };

            return new Edition { Title = "A Storm of Swords", Asin = asin, Book = book };
        }

        [Test]
        public void audiobook_asin_match_should_beat_mismatch()
        {
            var local = GivenLocalBooks("/audiobooks/A Storm of Swords.m4b", "B0036NQ9Z8");

            var match = DistanceCalculator.BookDistance(local, GivenEdition("B0036NQ9Z8")).NormalizedDistance();
            var mismatch = DistanceCalculator.BookDistance(local, GivenEdition("B00AAAAAAA")).NormalizedDistance();

            match.Should().BeLessThan(mismatch);
        }

        [Test]
        public void audiobook_asin_mismatch_should_be_weak_evidence()
        {
            var local = GivenLocalBooks("/audiobooks/A Storm of Swords.m4b", "B0036NQ9Z8");

            var mismatch = DistanceCalculator.BookDistance(local, GivenEdition("B00AAAAAAA")).NormalizedDistance();
            var noAsin = DistanceCalculator.BookDistance(local, GivenEdition(null)).NormalizedDistance();

            mismatch.Should().BeApproximately(noAsin, 0.001);
        }

        [Test]
        public void ebook_asin_mismatch_should_still_count()
        {
            var local = GivenLocalBooks("/books/A Storm of Swords.epub", "B0036NQ9Z8");

            var mismatch = DistanceCalculator.BookDistance(local, GivenEdition("B00AAAAAAA")).NormalizedDistance();

            mismatch.Should().BeGreaterThan(0.3);
        }

        [Test]
        public void should_reverse_single_reversed_author()
        {
            var input = new List<string> { "Last, First" };
            var authors = DistanceCalculator.GetAuthorVariants(input);

            authors.Should().Contain("First Last");
        }

        [Test]
        public void should_reverse_two_reversed_author()
        {
            var input = new List<string>
            {
                "Last, First",
                "Last2, First2"
            };

            var authors = DistanceCalculator.GetAuthorVariants(input);

            authors.Should().HaveCount(4);
            authors.Should().Contain("First Last");
            authors.Should().Contain("First2 Last2");
            authors.Should().Contain("Last, First");
            authors.Should().Contain("Last2, First2");
        }

        [Test]
        public void should_not_reverse_single_author()
        {
            var input = new List<string> { "First Last" };
            var authors = DistanceCalculator.GetAuthorVariants(input);

            authors.Should().HaveCount(1);
            authors.Should().Contain("First Last");
        }

        [TestCase("First1 Last1, First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1; First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1 & First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1 / First2 Last2", "First1 Last1", "First2 Last2")]
        [TestCase("First1 Last1 and First2 Last2", "First1 Last1", "First2 Last2")]
        public void should_split_concatenated_author(string inputString, string first, string second)
        {
            var input = new List<string> { inputString };
            var authors = DistanceCalculator.GetAuthorVariants(input);

            authors.Should().Contain(inputString);
            authors.Should().Contain(first);
            authors.Should().Contain(second);
            authors.Should().HaveCount(3);
        }

        [Test]
        public void should_split_concatenated_with_trailing_and()
        {
            var inputString = "First Last, First2 Last2 & First3 Last3";
            var input = new List<string> { inputString };
            var authors = DistanceCalculator.GetAuthorVariants(input);

            authors.Should().Contain(inputString);
            authors.Should().Contain("First Last");
            authors.Should().Contain("First2 Last2");
            authors.Should().Contain("First3 Last3");
            authors.Should().HaveCount(4);
        }

        [Test]
        public void should_not_split_if_multiple_input()
        {
            var input = new List<string>
            {
                "First Last",
                "Second Third, Fourth Fifth"
            };

            var authors = DistanceCalculator.GetAuthorVariants(input);

            authors.Should().HaveCount(2);
            authors.Should().Contain("First Last");
            authors.Should().Contain("Second Third, Fourth Fifth");
        }
    }
}
