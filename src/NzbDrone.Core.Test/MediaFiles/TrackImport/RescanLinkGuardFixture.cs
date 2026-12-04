using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.BookImport
{
    [TestFixture]
    public class RescanLinkGuardFixture : CoreTest<RescanLinkGuard>
    {
        private Author _author;
        private Book _childrenOfDune;
        private Book _messiahItalian;
        private Edition _childrenEdition;
        private Edition _messiahEdition;
        private string _path;
        private BookFile _linkedFile;

        [SetUp]
        public void Setup()
        {
            _author = new Author { Id = 1, Metadata = new AuthorMetadata { Name = "Frank Herbert" } };

            _childrenOfDune = new Book { Id = 669, Title = "Children of Dune" };
            _messiahItalian = new Book { Id = 671, Title = "Messia di Dune. Ciclo di Dune. Vol. 2" };

            _childrenEdition = new Edition { Id = 8976107, BookId = 669, Title = "Children of Dune", Isbn13 = "9780593098240" };
            _messiahEdition = new Edition { Id = 9000001, BookId = 671, Title = "Messia di Dune. Ciclo di Dune. Vol. 2", Isbn13 = "9788834739679" };

            _path = @"C:\audiobooks\Frank Herbert\Children of Dune\Frank Herbert - Children of Dune.mp3".AsOsAgnostic();

            // The file id changes each time a rescan re-adds the file, so it differs from the import's
            _linkedFile = new BookFile { Id = 3120, Path = _path, EditionId = _childrenEdition.Id, Edition = _childrenEdition };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFileWithPath(It.IsAny<List<string>>()))
                  .Returns(() => new List<BookFile> { _linkedFile });

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFileWithPath(_path))
                  .Returns(() => _linkedFile);

            Mocker.GetMock<IBookService>().Setup(s => s.GetBook(669)).Returns(_childrenOfDune);
            Mocker.GetMock<IBookService>().Setup(s => s.GetBook(671)).Returns(_messiahItalian);

            Mocker.GetMock<IEditionService>().Setup(s => s.GetEditionsByBook(669)).Returns(new List<Edition> { _childrenEdition });
            Mocker.GetMock<IEditionService>().Setup(s => s.GetEditionsByBook(671)).Returns(new List<Edition> { _messiahEdition });

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.GetByBook(It.IsAny<int>(), EntityHistoryEventType.BookFileImported))
                  .Returns(new List<EntityHistory>());
        }

        private void GivenImportHistory(string downloadId, bool manual = false, string importedPath = null)
        {
            var history = new EntityHistory
            {
                BookId = 669,
                EventType = EntityHistoryEventType.BookFileImported,
                DownloadId = downloadId
            };

            // stored camel-cased, as the database returns them
            history.Data.Add("fileId", "1129");
            history.Data.Add("importedPath", importedPath ?? _path);

            if (manual)
            {
                history.Data.Add("manualImport", "True");
            }

            Mocker.GetMock<IHistoryService>()
                  .Setup(s => s.GetByBook(669, EntityHistoryEventType.BookFileImported))
                  .Returns(new List<EntityHistory> { history });
        }

        private ImportDecision<LocalBook> GivenRescanMatch(Book book, Edition edition, string path = null, ParsedTrackInfo tags = null)
        {
            var localBook = new LocalBook
            {
                Path = path ?? _path,
                Author = _author,
                Book = book,
                Edition = edition,
                FileTrackInfo = tags ?? new ParsedTrackInfo
                {
                    Title = "Children of Dune",
                    BookTitle = "Children of Dune: Book Three in the Dune Chronicles",
                    Authors = new List<string> { "Frank Herbert" }
                }
            };

            return new ImportDecision<LocalBook>(localBook);
        }

        [Test]
        public void should_keep_a_link_made_by_a_grabbed_import_when_the_rescan_prefers_another_book()
        {
            GivenImportHistory("a655d0bb-f645-4caa-89b4-70b37d8a17c2");
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
            decision.Rejections.Should().ContainSingle(r => r.Reason.Contains("669"));
            Subject.GetConflicts().Should().BeEmpty();
        }

        [Test]
        public void should_keep_a_link_made_by_a_manual_import()
        {
            GivenImportHistory(null, manual: true);
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
        }

        [Test]
        public void should_match_the_import_by_file_id_after_a_rename()
        {
            GivenImportHistory("abc", importedPath: @"C:\audiobooks\old name.mp3".AsOsAgnostic());
            _linkedFile.Id = 1129;
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
        }

        [Test]
        public void should_keep_but_flag_a_link_when_the_tags_carry_the_other_books_isbn()
        {
            GivenImportHistory("abc");
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition, tags: new ParsedTrackInfo
            {
                Title = "Children of Dune",
                Isbn = "978-88-347-3967-9",
                Authors = new List<string> { "Frank Herbert" }
            });

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
            Subject.GetConflicts().Should().ContainSingle(c => c.Contains("ISBN") && c.Contains("671"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_keep_but_flag_a_link_when_title_and_author_name_only_the_other_book()
        {
            GivenImportHistory("abc");
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition, tags: new ParsedTrackInfo
            {
                BookTitle = "Messia di Dune",
                Authors = new List<string> { "Frank Herbert" }
            });

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
            Subject.GetConflicts().Should().ContainSingle(c => c.Contains("title"));
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_drop_a_conflict_once_the_file_is_on_another_book()
        {
            GivenImportHistory("abc");
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition, tags: new ParsedTrackInfo { Isbn = "9788834739679" });

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });
            ExceptionVerification.ExpectedWarns(1);

            _linkedFile = new BookFile { Id = 4000, Path = _path, EditionId = _messiahEdition.Id, Edition = _messiahEdition };

            Subject.GetConflicts().Should().BeEmpty();
        }

        [Test]
        public void should_let_a_link_without_import_history_change_as_before()
        {
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }

        [Test]
        public void should_not_trust_an_import_without_a_download_id_or_manual_import()
        {
            GivenImportHistory(null);
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }

        [Test]
        public void should_not_touch_a_file_the_rescan_matches_to_its_linked_book()
        {
            GivenImportHistory("abc");
            var decision = GivenRescanMatch(_childrenOfDune, _childrenEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }

        [Test]
        public void should_not_touch_a_new_unlinked_file()
        {
            GivenImportHistory("abc");
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition, path: @"C:\audiobooks\Frank Herbert\Dune Messiah\new.mp3".AsOsAgnostic());

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
            Mocker.GetMock<IHistoryService>().Verify(s => s.GetByBook(It.IsAny<int>(), It.IsAny<EntityHistoryEventType?>()), Times.Never());
        }

        [Test]
        public void should_not_touch_an_unmapped_file()
        {
            GivenImportHistory("abc");
            _linkedFile = new BookFile { Id = 5, Path = _path, EditionId = 0 };
            var decision = GivenRescanMatch(_messiahItalian, _messiahEdition);

            Subject.KeepImportedLinks(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }
    }
}
