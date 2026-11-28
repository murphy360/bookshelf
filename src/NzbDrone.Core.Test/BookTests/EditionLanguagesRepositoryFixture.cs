using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class EditionLanguagesRepositoryFixture : DbTest<EditionRepository, Edition>
    {
        private void GivenEditions(int bookId, params string[] languages)
        {
            var editions = new List<Edition>();

            foreach (var language in languages)
            {
                editions.Add(Builder<Edition>.CreateNew()
                    .With(e => e.Id = 0)
                    .With(e => e.BookId = bookId)
                    .With(e => e.ForeignEditionId = $"{bookId}-{editions.Count}")
                    .With(e => e.Language = language)
                    .Build());
            }

            Db.InsertMany(editions);
        }

        [Test]
        public void should_return_distinct_languages_per_book()
        {
            GivenEditions(1, "eng", "English", "Dutch", null, "");
            GivenEditions(2, "Catalan", "Not A Language");
            GivenEditions(3, null, "");

            var result = Subject.GetLanguagesByBook();

            result.Should().HaveCount(3);
            result[1].Should().Equal("eng", "nld");
            result[2].Should().Equal("Not A Language", "cat");
            result[3].Should().BeEmpty();
        }

        [Test]
        public void should_return_empty_when_no_editions()
        {
            Subject.GetLanguagesByBook().Should().BeEmpty();
        }
    }
}
