using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Books.Calibre;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Configuration.Events;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Test.Framework;
using CalibreExtensions = NzbDrone.Core.Books.Calibre.Extensions;

namespace NzbDrone.Core.Test.BookTests
{
    [TestFixture]
    public class LanguageAliasSettingFixture : CoreTest<LanguageAliasService>
    {
        [TearDown]
        public void TearDown()
        {
            CalibreExtensions.SetLanguageAliasOverrides(null);
        }

        private void GivenSetting(string text)
        {
            Mocker.GetMock<IConfigService>().SetupGet(s => s.LanguageAliases).Returns(text);
        }

        [Test]
        public void should_parse_label_and_code_lines()
        {
            var aliases = LanguageAliasParser.Parse("Elvish = eng\nfarsi=fas\r\n  Old  Norse   =   NON  ");

            aliases.Should().BeEquivalentTo(new Dictionary<string, string>
            {
                { "elvish", "eng" },
                { "farsi", "fas" },
                { "old norse", "non" }
            });
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   \n\n  \r\n")]
        [TestCase("# a comment = eng")]
        [TestCase("no separator")]
        [TestCase("= eng")]
        [TestCase("elvish =")]
        [TestCase("elvish = xx")]
        [TestCase("elvish = english")]
        [TestCase("elvish = en")]
        [TestCase("elvish = null")]
        public void should_ignore_blank_comment_and_invalid_lines(string text)
        {
            LanguageAliasParser.Parse(text).Should().BeEmpty();
        }

        [Test]
        public void should_report_invalid_lines_and_keep_valid_ones()
        {
            var aliases = LanguageAliasParser.Parse("elvish = eng\nbad line\nklingon = zz\n# comment", out var invalid);

            aliases["elvish"].Should().Be("eng");
            aliases.Should().HaveCount(1);
            invalid.Should().Equal("bad line", "klingon = zz");
        }

        [Test]
        public void should_use_the_last_line_for_a_repeated_label()
        {
            LanguageAliasParser.Parse("elvish = eng\nELVISH = fra")["elvish"].Should().Be("fra");
        }

        [Test]
        public void should_split_on_the_last_equals_sign()
        {
            LanguageAliasParser.Parse("a = b = eng").Should().ContainKey("a = b");
        }

        [Test]
        public void should_ignore_very_long_labels()
        {
            LanguageAliasParser.Parse(new string('x', 500) + " = eng").Should().BeEmpty();
        }

        [Test]
        public void should_map_labels_from_the_setting()
        {
            "Elvish".CanonicalizeLanguage().Should().BeNull();

            CalibreExtensions.SetLanguageAliasOverrides(LanguageAliasParser.Parse("elvish = eng"));

            "Elvish".CanonicalizeLanguage().Should().Be("eng");
            "Elvish (Sindarin)".CanonicalizeLanguage().Should().Be("eng");
            "Elvish, French".CanonicalizeLanguage().Should().Be("eng");
        }

        [Test]
        public void setting_should_take_precedence_over_the_file_and_iso_names()
        {
            "Gaelic".CanonicalizeLanguage().Should().Be("gla");
            "Dutch".CanonicalizeLanguage().Should().Be("nld");

            CalibreExtensions.SetLanguageAliasOverrides(LanguageAliasParser.Parse("gaelic = gle\ndutch = afr"));

            "Gaelic".CanonicalizeLanguage().Should().Be("gle");
            "Dutch".CanonicalizeLanguage().Should().Be("afr");
            "Flemish".CanonicalizeLanguage().Should().Be("nld");
        }

        [Test]
        public void clearing_the_setting_should_restore_the_file()
        {
            CalibreExtensions.SetLanguageAliasOverrides(LanguageAliasParser.Parse("gaelic = gle"));
            CalibreExtensions.SetLanguageAliasOverrides(null);

            "Gaelic".CanonicalizeLanguage().Should().Be("gla");
        }

        [Test]
        public void should_apply_the_setting_at_startup()
        {
            GivenSetting("elvish = eng");

            Subject.Handle(new ApplicationStartedEvent());

            "Elvish".CanonicalizeLanguage().Should().Be("eng");
        }

        [Test]
        public void should_apply_the_setting_when_settings_are_saved()
        {
            GivenSetting("elvish = eng");
            Subject.Handle(new ConfigSavedEvent());

            GivenSetting("elvish = fra\nnot valid");
            Subject.Handle(new ConfigSavedEvent());

            "Elvish".CanonicalizeLanguage().Should().Be("fra");
            CalibreExtensions.LanguageAliasOverrides.Should().HaveCount(1);
        }

        [Test]
        public void should_clear_the_setting_when_emptied()
        {
            GivenSetting("elvish = eng");
            Subject.Handle(new ConfigSavedEvent());

            GivenSetting(string.Empty);
            Subject.Handle(new ConfigSavedEvent());

            "Elvish".CanonicalizeLanguage().Should().BeNull();
        }
    }
}
