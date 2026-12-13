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
    public class NewspaperYearFixture : CoreTest<FileNameBuilder>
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

        [TestCase("The Mist", 2017, "2017\\The Mist")]
        [TestCase("A", 2021, "2021\\A")]
        [TestCase("30 Rock", 2006, "2006\\30 Rock")]
        public void should_get_expected_folder_name_back(string title, int year, string expected)
        {
            _newspaper.Title = title;
            _newspaper.Year = year;
            _namingConfig.NewspaperFolderFormat = "{Newspaper Year}\\{Newspaper Title}";

            Subject.GetNewspaperFolder(_newspaper).Should().Be(expected);
        }
    }
}
