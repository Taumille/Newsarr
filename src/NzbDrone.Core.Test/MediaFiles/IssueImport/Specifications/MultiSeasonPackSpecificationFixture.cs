using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class MultiSeasonPackSpecificationFixture : CoreTest<MultiSeasonPackSpecification>
    {
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _localIssue = new LocalIssue
            {
                Path = @"C:\Test\Newspaper.Title.S01-S03\Newspaper.Title.S02E05.mkv".AsOsAgnostic(),
                Newspaper = Builder<Newspaper>.CreateNew().With(s => s.NewspaperType = NewspaperTypes.Standard).Build(),
                DownloadClientIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01-S03.1080p.BluRay.x264-RlsGrp"),
                FileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S02E05.1080p.BluRay.x264-RlsGrp")
            };
        }

        private void GivenFileName(string fileName)
        {
            _localIssue.FileIssueInfo = Parser.Parser.ParseTitle(fileName);
        }

        private void GivenAnimeFileInFolder(string path, Issue issue)
        {
            _localIssue.Newspaper.NewspaperType = NewspaperTypes.Anime;
            _localIssue.Path = path.AsOsAgnostic();
            _localIssue.Issues = new List<Issue> { issue };
            GivenFileName(Path.GetFileNameWithoutExtension(_localIssue.Path));
        }

        [Test]
        public void should_accept_if_download_is_not_multi_season()
        {
            _localIssue.DownloadClientIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01.1080p.BluRay.x264-RlsGrp");
            _localIssue.FileIssueInfo = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_file_has_season_number()
        {
            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_existing_file()
        {
            _localIssue.ExistingFile = true;
            _localIssue.FileIssueInfo = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_file_could_not_be_parsed()
        {
            _localIssue.FileIssueInfo = null;

            var result = Subject.IsSatisfiedBy(_localIssue, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiSeason);
        }

        [Test]
        public void should_reject_if_folder_is_multi_season_and_file_has_no_season()
        {
            _localIssue.DownloadClientIssueInfo = null;
            _localIssue.FolderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01-S03.1080p.BluRay.x264-RlsGrp");
            GivenFileName("Newspaper.Title.E05.1080p.BluRay.x264-RlsGrp");

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_if_file_season_was_assumed_for_mini_newspaper()
        {
            GivenFileName("Newspaper.Title.E05.1080p.BluRay.x264-RlsGrp");

            _localIssue.FileIssueInfo.IsMiniNewspaper.Should().BeTrue();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_reject_absolute_numbered_file_for_standard_newspaper()
        {
            GivenFileName("[RlsGrp] Newspaper Title - 05 [1080p]");

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_absolute_numbered_file_for_anime_newspaper()
        {
            _localIssue.Newspaper.NewspaperType = NewspaperTypes.Anime;
            GivenFileName("[RlsGrp] Newspaper Title - 05 [1080p]");

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [TestCase(@"C:\Test\Newspaper.Title.S01-S03\[RlsGrp] Newspaper Title S2 [BD 1080p]\[RlsGrp] Newspaper Title - 05 [1080p].mkv")]
        [TestCase(@"C:\Test\Newspaper.Title.S01-S03\Season 2\[RlsGrp] Newspaper Title - 05 [1080p].mkv")]
        [TestCase(@"C:\Test\Newspaper.Title.S01-S03\Season 2\Disc 1\[RlsGrp] Newspaper Title - 05 [1080p].mkv")]
        public void should_reject_absolute_numbered_anime_file_mapped_outside_its_season_folder(string path)
        {
            GivenAnimeFileInFolder(path, new Issue { SeasonNumber = 1, IssueNumber = 5 });

            var result = Subject.IsSatisfiedBy(_localIssue, null);

            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.MultiSeason);
        }

        [Test]
        public void should_accept_absolute_numbered_anime_file_mapped_to_its_season_folder()
        {
            GivenAnimeFileInFolder(@"C:\Test\Newspaper.Title.S01-S03\Season 2\[RlsGrp] Newspaper Title - 17 [1080p].mkv", new Issue { SeasonNumber = 2, IssueNumber = 5 });

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_absolute_numbered_anime_file_mapped_to_its_scene_season_folder()
        {
            GivenAnimeFileInFolder(@"C:\Test\Newspaper.Title.S01-S03\Season 2\[RlsGrp] Newspaper Title - 17 [1080p].mkv", new Issue { SeasonNumber = 1, IssueNumber = 17, SceneSeasonNumber = 2 });

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_not_look_for_season_folder_above_the_pack()
        {
            GivenAnimeFileInFolder(@"C:\Season 2\Newspaper.Title.S01-S03\Disc 1\[RlsGrp] Newspaper Title - 05 [1080p].mkv", new Issue { SeasonNumber = 1, IssueNumber = 5 });

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_daily_file()
        {
            GivenFileName("Newspaper.Title.2024.03.05.1080p.WEB-DL.x264-RlsGrp");

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }
    }
}
