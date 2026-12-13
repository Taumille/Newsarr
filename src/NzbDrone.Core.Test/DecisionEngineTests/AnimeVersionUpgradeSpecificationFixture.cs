using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class AnimeVersionUpgradeSpecificationFixture : CoreTest<AnimeVersionUpgradeSpecification>
    {
        private AnimeVersionUpgradeSpecification _subject;
        private RemoteIssue _remoteIssue;
        private IssueFile _issueFile;

        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.PreferAndUpgrade);

            Mocker.Resolve<UpgradableSpecification>();
            _subject = Mocker.Resolve<AnimeVersionUpgradeSpecification>();

            _issueFile = new IssueFile
                           {
                               Quality = new QualityModel(Quality.HDTV720p, new Revision()),
                               ReleaseGroup = "DRONE2"
                           };

            _remoteIssue = new RemoteIssue();
            _remoteIssue.Newspaper = new Newspaper { NewspaperType = NewspaperTypes.Anime };
            _remoteIssue.ParsedIssueInfo = new ParsedIssueInfo
                                               {
                                                   Quality = new QualityModel(Quality.HDTV720p, new Revision(2)),
                                                   ReleaseGroup = "DRONE"
                                               };

            _remoteIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                      .All()
                                                      .With(e => e.IssueFile = _issueFile)
                                                      .Build()
                                                      .ToList();
        }

        private void GivenStandardNewspaper()
        {
            _remoteIssue.Newspaper.NewspaperType = NewspaperTypes.Standard;
        }

        private void GivenNoVersionUpgrade()
        {
            _remoteIssue.ParsedIssueInfo.Quality.Revision = new Revision();
        }

        [Test]
        public void should_be_true_when_no_existing_file()
        {
            _remoteIssue.Issues.First().IssueFileId = 0;

            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_newspaper_is_not_anime()
        {
            GivenStandardNewspaper();
            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_if_is_not_a_version_upgrade_for_existing_file()
        {
            GivenNoVersionUpgrade();
            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_true_when_release_group_matches()
        {
            _issueFile.ReleaseGroup = _remoteIssue.ParsedIssueInfo.ReleaseGroup;

            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_false_when_existing_file_doesnt_have_a_release_group()
        {
            _issueFile.ReleaseGroup = string.Empty;
            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_should_be_false_when_release_doesnt_have_a_release_group()
        {
            _remoteIssue.ParsedIssueInfo.ReleaseGroup = string.Empty;
            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_false_when_release_group_does_not_match()
        {
            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_repacks_are_not_preferred()
        {
            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            _subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }
    }
}
