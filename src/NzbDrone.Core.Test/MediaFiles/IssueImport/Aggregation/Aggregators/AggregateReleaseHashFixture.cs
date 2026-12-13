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
    public class AggregateReleaseHashFixture : CoreTest<AggregateReleaseHash>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew().Build();
        }

        [Test]
        public void should_prefer_file()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 (1280x720 10bit AAC) [ABCDEF01]");
            var folderIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 [12345678]");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 (1280x720 10bit AAC) [ABCD1234]");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseHash.Should().Be("ABCDEF01");
        }

        [Test]
        public void should_fallback_to_downloadclient()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 (1280x720 10bit AAC)");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 (1280x720 10bit AAC) [ABCD1234]");
            var folderIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 [12345678]");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseHash.Should().Be("ABCD1234");
        }

        [Test]
        public void should_fallback_to_folder()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 (1280x720 10bit AAC)");
            var downloadClientIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 (1280x720 10bit AAC)");
            var folderIssueInfo = Parser.Parser.ParseTitle("[DHD] Newspaper Title! - 08 [12345678]");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                DownloadClientIssueInfo = downloadClientIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.WEB-DL.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            localIssue.ReleaseHash.Should().Be("12345678");
        }
    }
}
