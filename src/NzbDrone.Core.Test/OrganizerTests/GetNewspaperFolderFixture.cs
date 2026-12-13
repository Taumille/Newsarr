using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]

    public class GetNewspaperFolderFixture : CoreTest<FileNameBuilder>
    {
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _namingConfig = NamingConfig.Default;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);
        }

        [TestCase("30 Rock", "{Newspaper Title}", "30 Rock")]
        [TestCase("30 Rock", "{Newspaper.Title}", "30.Rock")]
        [TestCase("24/7 Road to the NHL Winter Classic", "{Newspaper Title}", "24+7 Road to the NHL Winter Classic")]
        [TestCase("Venture Bros.", "{Newspaper.Title}", "Venture.Bros")]
        [TestCase(".hack", "{Newspaper.Title}", "hack")]
        [TestCase("30 Rock", ".{Newspaper.Title}.", "30.Rock")]
        public void should_use_newspaperFolderFormat_to_build_folder_name(string newspaperTitle, string format, string expected)
        {
            _namingConfig.NewspaperFolderFormat = format;

            var newspaper = new Newspaper { Title = newspaperTitle };

            Subject.GetNewspaperFolder(newspaper).Should().Be(expected);
        }
    }
}
