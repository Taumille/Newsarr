using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class TruncatedNewspaperTitleFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private NamingConfig _namingConfig;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                    .CreateNew()
                    .With(s => s.Title = "Newspaper Title")
                    .Build();

            _namingConfig = NamingConfig.Default;
            _namingConfig.MultiIssueStyle = 0;
            _namingConfig.RenameIssues = true;

            Mocker.GetMock<INamingConfigService>()
                  .Setup(c => c.GetConfig()).Returns(_namingConfig);

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        [TestCase("{Newspaper Title:16}", "The Fantastic...")]
        [TestCase("{Newspaper TitleThe:17}", "Fantastic Life...")]
        [TestCase("{Newspaper CleanTitle:-13}", "...Mr. Sisko")]
        public void should_truncate_newspaper_title(string format, string expected)
        {
            _newspaper.Title = "The Fantastic Life of Mr. Sisko";
            _namingConfig.NewspaperFolderFormat = format;

            var result = Subject.GetNewspaperFolder(_newspaper, _namingConfig);
            result.Should().Be(expected);
        }
    }
}
