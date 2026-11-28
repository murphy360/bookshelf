using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class DistinctLanguagesFixture : CoreTest
    {
        [Test]
        public void distinct_languages_should_canonicalize_and_skip_empty()
        {
            var languages = new[] { "eng", "English", null, "", " ", "Dutch", "nld", "Catalan", "Not A Language" };

            languages.DistinctLanguages().Should().Equal("Not A Language", "cat", "eng", "nld");
        }

        [Test]
        public void distinct_languages_should_handle_null()
        {
            ((string[])null).DistinctLanguages().Should().BeEmpty();
        }
    }
}
