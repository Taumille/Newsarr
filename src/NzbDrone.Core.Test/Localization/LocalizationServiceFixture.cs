using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Localization
{
    [TestFixture]
    public class LocalizationServiceFixture : CoreTest<LocalizationService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns((int)Language.English);

            Mocker.GetMock<IAppFolderInfo>().Setup(m => m.StartUpFolder).Returns(TestContext.CurrentContext.TestDirectory);
        }

        [Test]
        public void should_get_string_in_dictionary_if_lang_exists_and_string_exists()
        {
            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("UI Language");
        }

        [Test]
        public void should_get_string_in_french()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns((int)Language.French);

            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("Langue de l'interface utilisateur");

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_get_string_in_default_dictionary_if_unknown_language_and_string_exists()
        {
            Mocker.GetMock<IConfigService>().Setup(m => m.UILanguage).Returns(0);
            var localizedString = Subject.GetLocalizedString("UiLanguage");

            localizedString.Should().Be("UI Language");
        }

        [Test]
        public void should_return_argument_if_string_doesnt_exists()
        {
            var localizedString = Subject.GetLocalizedString("badString");

            localizedString.Should().Be("badString");
        }

        [Test]
        public void should_return_argument_if_string_doesnt_exists_default_lang()
        {
            var localizedString = Subject.GetLocalizedString("badString");

            localizedString.Should().Be("badString");
        }

        [Test]
        public void should_throw_if_empty_string_passed()
        {
            Assert.Throws<ArgumentNullException>(() => Subject.GetLocalizedString(""));
        }

        [Test]
        public void should_throw_if_null_string_passed()
        {
            Assert.Throws<ArgumentNullException>(() => Subject.GetLocalizedString(null));
        }

        [Test]
        public void english_locale_should_not_use_tv_terminology_outside_naming_tokens()
        {
            // The English locale is the canonical UI wording for Newsarr. It must
            // not show TV wording ("series"/"season"/"episode"/"TVDB") to users.
            //
            // Naming tokens such as {Episode Title} / {Series Title} and the Plex
            // domain (Plex.tv) are literal identifiers, so they are stripped /
            // whitelisted before matching.
            var path = Path.Combine(TestContext.CurrentContext.TestDirectory, "Localization", "Core", "en.json");
            var dictionary = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path));

            var allowedKeys = new HashSet<string>
            {
                "EpisodeTitle",
                "SeriesTitle",
                "ImportListsPlexSettingsAuthenticateWithPlex",
                "NotificationsPlexSettingsAuthenticateWithPlexTv",
                "NotificationsPlexSettingsServerHelpText"
            };

            var tokens = new Regex(@"\{[^}]*\}");
            var terms = new Regex(@"\b(series|episode|episodes|season|seasons|tv|tvdb)\b", RegexOptions.IgnoreCase);

            var offenders = dictionary
                .Where(kv => !allowedKeys.Contains(kv.Key))
                .Where(kv => terms.IsMatch(tokens.Replace(kv.Value, " ")))
                .Select(kv => $"{kv.Key} = {kv.Value}")
                .ToList();

            offenders.Should().BeEmpty();
        }
    }
}
