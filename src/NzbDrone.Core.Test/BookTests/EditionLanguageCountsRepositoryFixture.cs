using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class EditionLanguageCountsRepositoryFixture : DbTest<EditionRepository, Edition>
    {
        private void GivenEditions(params string[] languages)
        {
            var editions = new List<Edition>();

            foreach (var language in languages)
            {
                editions.Add(Builder<Edition>.CreateNew()
                    .With(e => e.Id = 0)
                    .With(e => e.BookId = 1)
                    .With(e => e.ForeignEditionId = $"edition-{editions.Count}")
                    .With(e => e.Language = language)
                    .Build());
            }

            Db.InsertMany(editions);
        }

        [Test]
        public void should_count_editions_per_stored_label()
        {
            GivenEditions("eng", "eng", "Dutch; Flemish", "Algonquian languages", null, "");

            var counts = Subject.GetLanguageCounts();

            counts.Should().BeEquivalentTo(new Dictionary<string, int>
            {
                { "eng", 2 },
                { "Dutch; Flemish", 1 },
                { "Algonquian languages", 1 }
            });
        }

        [Test]
        public void should_return_empty_when_no_editions()
        {
            Subject.GetLanguageCounts().Should().BeEmpty();
        }
    }
}
