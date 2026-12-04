using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.BookImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.BookImport
{
    [TestFixture]
    public class RescanInPlaceUpdateFixture : CoreTest<RescanInPlaceUpdate>
    {
        private Author _author;
        private Book _wizardAndGlass;
        private Book _drawingOfTheThree;
        private Edition _wizardEdition;
        private Edition _drawingEdition;
        private string _path;
        private string _newPath;
        private BookFile _linkedFile;

        [SetUp]
        public void Setup()
        {
            _author = new Author { Id = 1, Metadata = new AuthorMetadata { Name = "Stephen King" } };

            _wizardAndGlass = new Book { Id = 122, Title = "Wizard and Glass" };
            _drawingOfTheThree = new Book { Id = 57, Title = "The Drawing of the Three" };

            _wizardEdition = new Edition { Id = 378914, BookId = 122, Title = "Wizard and Glass" };
            _drawingEdition = new Edition { Id = 378900, BookId = 57, Title = "The Drawing of the Three" };

            _path = @"C:\audiobooks\Stephen King\The Dark Tower\4 - Wizard and glass. (1997)\01.mp3".AsOsAgnostic();
            _newPath = @"C:\audiobooks\Stephen King\The Dark Tower\4 - Wizard and glass. (1997)\18.mp3".AsOsAgnostic();

            _linkedFile = new BookFile { Id = 2961, Path = _path, EditionId = _wizardEdition.Id, Edition = _wizardEdition };

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFileWithPath(It.IsAny<List<string>>()))
                  .Returns(() => new List<BookFile> { _linkedFile });
        }

        private ImportDecision<LocalBook> GivenMatch(Book book, Edition edition, string path = null, bool existingFile = true)
        {
            var localBook = new LocalBook
            {
                Path = path ?? _path,
                Author = _author,
                Book = book,
                Edition = edition,
                ExistingFile = existingFile,
                FileTrackInfo = new ParsedTrackInfo { Title = "Wizard and Glass", SeriesTitle = "The Dark Tower" }
            };

            return new ImportDecision<LocalBook>(localBook);
        }

        [Test]
        public void should_update_a_linked_file_in_place_when_the_rescan_matches_the_same_book()
        {
            var decision = GivenMatch(_wizardAndGlass, _wizardEdition);

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
            decision.Rejections.Should().ContainSingle(r => r.Reason.Contains("in place") && r.Reason.Contains("2961"));
        }

        [Test]
        public void should_update_in_place_when_the_rescan_matches_another_edition_of_the_same_book()
        {
            var otherEdition = new Edition { Id = 400001, BookId = 122, Title = "Wizard and Glass (Unabridged)" };
            var decision = GivenMatch(_wizardAndGlass, otherEdition);

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeFalse();
        }

        [Test]
        public void should_leave_a_match_to_another_book_to_the_link_guard()
        {
            var decision = GivenMatch(_drawingOfTheThree, _drawingEdition);

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }

        [Test]
        public void should_import_a_new_file_in_the_book_folder()
        {
            var decision = GivenMatch(_wizardAndGlass, _wizardEdition, _newPath);

            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFileWithPath(It.IsAny<List<string>>()))
                  .Returns(new List<BookFile>());

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }

        [Test]
        public void should_import_an_unmatched_file_record_that_now_matches()
        {
            _linkedFile = new BookFile { Id = 2970, Path = _path, EditionId = 0 };
            var decision = GivenMatch(_wizardAndGlass, _wizardEdition);

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
        }

        [Test]
        public void should_import_a_grabbed_download_into_a_book_that_has_files()
        {
            var download = @"C:\downloads\Stephen King - Wizard and Glass\01.mp3".AsOsAgnostic();
            var decision = GivenMatch(_wizardAndGlass, _wizardEdition, download, existingFile: false);

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Approved.Should().BeTrue();
            Mocker.GetMock<IMediaFileService>()
                  .Verify(s => s.GetFileWithPath(It.IsAny<List<string>>()), Times.Never());
        }

        [Test]
        public void should_not_touch_rejected_decisions()
        {
            var decision = new ImportDecision<LocalBook>(GivenMatch(_wizardAndGlass, _wizardEdition).Item, new DecisionEngine.Rejection("Not an upgrade"));

            Subject.KeepLinkedFilesInPlace(new List<ImportDecision<LocalBook>> { decision });

            decision.Rejections.Should().ContainSingle(r => r.Reason == "Not an upgrade");
        }
    }
}
