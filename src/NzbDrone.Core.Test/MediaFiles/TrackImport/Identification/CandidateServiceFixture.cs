using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaFiles.BookImport.Identification;
using NzbDrone.Core.MetadataSource;
using NzbDrone.Core.MetadataSource.Goodreads;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.MediaFiles.BookImport.Identification
{
    [TestFixture]
    public class CandidateServiceFixture : CoreTest<CandidateService>
    {
        private LocalEdition GivenLocalEdition(string asin)
        {
            return new LocalEdition
            {
                LocalBooks = new List<LocalBook>
                {
                    new LocalBook
                    {
                        Path = "/audiobooks/A Storm of Swords [B0036NQ9Z8]/Part 1.m4b",
                        FileTrackInfo = new ParsedTrackInfo
                        {
                            Authors = new List<string> { "George R. R. Martin" },
                            BookTitle = "A Storm of Swords",
                            Asin = asin
                        }
                    }
                }
            };
        }

        private List<Book> GivenBook(string foreignEditionId)
        {
            var book = new Book { ForeignBookId = "book-" + foreignEditionId };
            book.Editions = new List<Edition> { new Edition { ForeignEditionId = foreignEditionId } };

            return new List<Book> { book };
        }

        [Test]
        public void should_search_by_asin_and_skip_title_search_when_found()
        {
            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchByAsin("B0036NQ9Z8"))
                .Returns(GivenBook("asin-edition"));

            var candidates = Subject.GetRemoteCandidates(GivenLocalEdition("B0036NQ9Z8"), null).ToList();

            candidates.Select(x => x.Edition.ForeignEditionId).Should().Equal("asin-edition");

            Mocker.GetMock<ISearchForNewBook>()
                .Verify(s => s.SearchForNewBook(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_fall_back_to_title_search_when_asin_search_finds_nothing()
        {
            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchByAsin("B0036NQ9Z8"))
                .Returns(new List<Book>());

            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchForNewBook("A Storm of Swords", "George R. R. Martin", true))
                .Returns(GivenBook("title-edition"));

            var candidates = Subject.GetRemoteCandidates(GivenLocalEdition("B0036NQ9Z8"), null).ToList();

            candidates.Select(x => x.Edition.ForeignEditionId).Should().Equal("title-edition");

            Mocker.GetMock<ISearchForNewBook>()
                .Verify(s => s.SearchByAsin("B0036NQ9Z8"), Times.Once());
        }

        [Test]
        public void should_fall_back_to_title_search_when_asin_search_fails()
        {
            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchByAsin("B0036NQ9Z8"))
                .Throws(new GoodreadsException("Bad search"));

            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchForNewBook("A Storm of Swords", "George R. R. Martin", true))
                .Returns(GivenBook("title-edition"));

            var candidates = Subject.GetRemoteCandidates(GivenLocalEdition("B0036NQ9Z8"), null).ToList();

            candidates.Select(x => x.Edition.ForeignEditionId).Should().Equal("title-edition");
        }

        [Test]
        public void should_not_search_by_asin_without_one()
        {
            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchForNewBook("A Storm of Swords", "George R. R. Martin", true))
                .Returns(GivenBook("title-edition"));

            Subject.GetRemoteCandidates(GivenLocalEdition(null), null).ToList();

            Mocker.GetMock<ISearchForNewBook>()
                .Verify(s => s.SearchByAsin(It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void should_not_throw_on_goodreads_exception()
        {
            Mocker.GetMock<ISearchForNewBook>()
                .Setup(s => s.SearchForNewBook(It.IsAny<string>(), It.IsAny<string>(), true))
                .Throws(new GoodreadsException("Bad search"));

            var edition = new LocalEdition
            {
                LocalBooks = new List<LocalBook>
                {
                    new LocalBook
                    {
                        FileTrackInfo = new ParsedTrackInfo
                        {
                            Authors = new List<string> { "Author" },
                            BookTitle = "Book"
                        }
                    }
                }
            };

            Subject.GetRemoteCandidates(edition, null).Should().BeEmpty();
        }
    }
}
