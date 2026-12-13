using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AggregateReleaseGroupFixture : CoreTest<AggregateReleaseGroup>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew().Build();
        }

        [Test]
        public void should_not_use_downloadclient_for_full_season()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Wizzy");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01.WEB-DL-Viva");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_not_use_folder_for_full_season()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Wizzy");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01.WEB-DL-Drone");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseGroup.Should().Be("Wizzy");
        }

        [Test]
        public void should_prefer_downloadclient()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Wizzy");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Drone");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Viva");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseGroup.Should().Be("Viva");
        }

        [Test]
        public void should_prefer_folder()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Wizzy");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Drone");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseGroup.Should().Be("Drone");
        }

        [Test]
        public void should_fallback_to_file()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL-Wizzy");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01.WEB-DL");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseGroup.Should().Be("Wizzy");
        }
    }
}
