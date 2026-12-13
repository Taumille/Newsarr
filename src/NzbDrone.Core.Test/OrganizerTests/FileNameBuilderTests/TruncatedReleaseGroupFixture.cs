using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests.FileNameBuilderTests
{
    [TestFixture]

    public class TruncatedReleaseGroupFixture : CoreTest<FileNameBuilder>
    {
        private Newspaper _newspaper;
        private List<Issue> _issues;
        private IssueFile _issueFile;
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

            _issues = new List<Issue>
                        {
                            Builder<Issue>.CreateNew()
                                            .With(e => e.Title = "Issue Title 1")
                                            .With(e => e.SeasonNumber = 1)
                                            .With(e => e.IssueNumber = 1)
                                            .Build()
                        };

            _issueFile = new IssueFile { Quality = new QualityModel(Quality.HDTV720p), ReleaseGroup = "NewsarrTest" };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(Moq.It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<ICustomFormatService>()
                  .Setup(v => v.All())
                  .Returns(new List<CustomFormat>());
        }

        private void GivenProper()
        {
            _issueFile.Quality.Revision.Version = 2;
        }

        [Test]
        public void should_truncate_from_beginning()
        {
            _newspaper.Title = "The Fantastic Life of Mr. Sisko";

            _issueFile.Quality.Quality = Quality.Bluray1080p;
            _issueFile.ReleaseGroup = "IWishIWasALittleBitTallerIWishIWasABallerIWishIHadAGirlWhoLookedGoodIWouldCallHerIWishIHadARabbitInAHatWithABatAndASixFourImpala";
            _issues = _issues.Take(1).ToList();
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}-{ReleaseGroup:12}";

            var result = Subject.BuildFileName(_issues, _newspaper, _issueFile, ".mkv");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - S01E01 - Issue Title 1 Bluray-1080p-IWishIWas....mkv");
        }

        [Test]
        public void should_truncate_from_from_end()
        {
            _newspaper.Title = "The Fantastic Life of Mr. Sisko";

            _issueFile.Quality.Quality = Quality.Bluray1080p;
            _issueFile.ReleaseGroup = "IWishIWasALittleBitTallerIWishIWasABallerIWishIHadAGirlWhoLookedGoodIWouldCallHerIWishIHadARabbitInAHatWithABatAndASixFourImpala";
            _issues = _issues.Take(1).ToList();
            _namingConfig.StandardIssueFormat = "{Newspaper Title} - S{season:00}E{issue:00} - {Issue Title} {Quality Full}-{ReleaseGroup:-17}";

            var result = Subject.BuildFileName(_issues, _newspaper, _issueFile, ".mkv");
            result.Length.Should().BeLessOrEqualTo(255);
            result.Should().Be("The Fantastic Life of Mr. Sisko - S01E01 - Issue Title 1 Bluray-1080p-...ASixFourImpala.mkv");
        }
    }
}
