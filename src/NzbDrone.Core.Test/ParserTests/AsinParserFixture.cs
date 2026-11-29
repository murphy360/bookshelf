using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class AsinParserFixture : CoreTest
    {
        [TestCase("B0036NQ9Z8", "B0036NQ9Z8")]
        [TestCase(" b0036nq9z8 ", "B0036NQ9Z8")]
        [TestCase("0553381709", "0553381709")]
        [TestCase("055338170X", "055338170X")]
        public void should_normalize_valid_asin(string value, string expected)
        {
            AsinParser.Normalize(value).Should().Be(expected);
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("B0036NQ9Z")]
        [TestCase("B0036NQ9Z88")]
        [TestCase("A0036NQ9Z8")]
        [TestCase("B0036NQ-Z8")]
        [TestCase("05533817X9")]
        [TestCase("9780553381702")]
        public void should_ignore_invalid_asin(string value)
        {
            AsinParser.Normalize(value).Should().BeNull();
        }

        [TestCase(@"C:\audiobooks\A Storm of Swords [B0036NQ9Z8]\A Storm of Swords [B0036NQ9Z8].m4b", "B0036NQ9Z8")]
        [TestCase(@"C:\audiobooks\A Storm of Swords [B0036NQ9Z8]\A Storm of Swords.m4b", "B0036NQ9Z8")]
        [TestCase(@"C:\audiobooks\A Storm of Swords\A Storm of Swords [B0036NQ9Z8] - 01 - Prologue.mp3", "B0036NQ9Z8")]
        [TestCase(@"C:\audiobooks\Some Book [0553381709]\Some Book.m4b", "0553381709")]
        public void should_parse_asin_from_path(string path, string expected)
        {
            AsinParser.ParseFromPath(path.AsOsAgnostic()).Should().Be(expected);
        }

        [TestCase(@"C:\audiobooks\A Storm of Swords\A Storm of Swords.m4b")]
        [TestCase(@"C:\audiobooks\Book [2004]\Book [Unabridged].m4b")]
        [TestCase(@"C:\audiobooks\Book [ABCDEFGHIJ]\Book.m4b")]
        [TestCase(@"C:\audiobooks\Two [B0036NQ9Z8] [B00AAAAAAA]\Two.m4b")]
        public void should_not_parse_asin_from_path(string path)
        {
            AsinParser.ParseFromPath(path.AsOsAgnostic()).Should().BeNull();
        }

        [Test]
        public void file_name_should_win_over_folder_name()
        {
            AsinParser.ParseFromPath(@"C:\audiobooks\Box Set [B00AAAAAAA]\Book One [B0036NQ9Z8].m4b".AsOsAgnostic())
                .Should().Be("B0036NQ9Z8");
        }
    }
}
