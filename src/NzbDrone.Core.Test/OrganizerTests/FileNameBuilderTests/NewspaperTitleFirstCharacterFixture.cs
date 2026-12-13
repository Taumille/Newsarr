using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]
    public class NewspaperTitleFirstCharacterFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                    .CreateNew()
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));
        }

        [TestCase("The Mist", "M\\The Mist")]
        [TestCase("A", "A\\A")]
        [TestCase("30 Rock", "3\\30 Rock")]
        [TestCase("The '80s Greatest", "8\\The '80s Greatest")]
        [TestCase("좀비버스", "좀\\좀비버스")]
        [TestCase("¡Mucha Lucha!", "M\\¡Mucha Lucha!")]
        [TestCase(".hack", "H\\hack")]
        [TestCase("Ütopya", "U\\Ütopya")]
        [TestCase("Æon Flux", "A\\Æon Flux")]

        public void should_get_expected_folder_name_back(string title, string expected)
        {
            _newspaper.Title = title;
            _namingConfig.NewspaperFolderFormat = "{Newspaper TitleFirstCharacter}\\{Newspaper Title}";

            Subject.GetNewspaperFolder(_newspaper).Should().Be(expected);
        }

        [Test]
        public void should_be_able_to_use_lower_case_first_character()
        {
            _newspaper.Title = "Westworld";
            _namingConfig.NewspaperFolderFormat = "{newspaper titlefirstcharacter}\\{newspaper title}";

            Subject.GetNewspaperFolder(_newspaper).Should().Be("w\\westworld");
        }
    }
}
