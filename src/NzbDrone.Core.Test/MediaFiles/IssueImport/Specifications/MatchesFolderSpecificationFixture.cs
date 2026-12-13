using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class MatchesFolderSpecificationFixture : CoreTest<MatchesFolderSpecification>
    {
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _localIssue = Builder<LocalIssue>.CreateNew()
                                                 .With(l => l.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01.720p.HDTV-Newsarr\S01E05.mkv".AsOsAgnostic())
                                                 .With(l => l.FileIssueInfo =
                                                     Builder<ParsedIssueInfo>.CreateNew()
                                                                               .With(p => p.IssueNumbers = [5])
                                                                               .With(p => p.SeasonNumbers = [1])
                                                                               .With(p => p.FullSeason = false)
                                                                               .Build())
                                                 .With(l => l.FolderIssueInfo =
                                                     Builder<ParsedIssueInfo>.CreateNew()
                                                                               .With(p => p.IssueNumbers = [1])
                                                                               .With(p => p.SeasonNumbers = [1])
                                                                               .With(p => p.FullSeason = false)
                                                                               .Build())
                                                 .Build();
        }

        private void GivenIssues(ParsedIssueInfo parsedIssueInfo, int[] issueNumbers)
        {
            var seasonNumber = parsedIssueInfo.SeasonNumbers.First();

            var issues = issueNumbers.Select(n =>
                Builder<Issue>.CreateNew()
                                .With(e => e.Id = (seasonNumber * 10) + n)
                                .With(e => e.SeasonNumber = seasonNumber)
                                .With(e => e.IssueNumber = n)
                                .Build())
            .ToList();

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetIssues(parsedIssueInfo, It.IsAny<Newspaper>(), true, null))
                  .Returns(issues);
        }

        [Test]
        public void should_be_accepted_for_existing_file()
        {
            _localIssue.ExistingFile = true;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_folder_name_is_not_parseable()
        {
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title\S01E01.mkv".AsOsAgnostic();
            _localIssue.FolderIssueInfo = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_name_is_not_parseable()
        {
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01\AFDAFD.mkv".AsOsAgnostic();
            _localIssue.FileIssueInfo = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_should_be_accepted_for_full_season()
        {
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01\S01E01.mkv".AsOsAgnostic();
            _localIssue.FolderIssueInfo.IssueNumbers = Array.Empty<int>();
            _localIssue.FolderIssueInfo.FullSeason = true;

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, [1, 2, 3, 4, 5]);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_the_same_issue()
        {
            _localIssue.FileIssueInfo.IssueNumbers = [1];
            _localIssue.FolderIssueInfo.IssueNumbers = [1];
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01.720p.HDTV-Newsarr\S01E01.mkv".AsOsAgnostic();

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_is_one_issue_in_folder()
        {
            _localIssue.FileIssueInfo.IssueNumbers = [1];
            _localIssue.FolderIssueInfo.IssueNumbers = [1];
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01E02.720p.HDTV-Newsarr\S01E01.mkv".AsOsAgnostic();

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_disregard_subfolder()
        {
            _localIssue.FileIssueInfo.IssueNumbers = [5, 6];
            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01E02.720p.HDTV-Newsarr\S01E05E06.mkv".AsOsAgnostic();

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_same_issue()
        {
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01.720p.HDTV-Newsarr\S01E05.mkv".AsOsAgnostic();

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_the_same_issues()
        {
            _localIssue.FileIssueInfo.IssueNumbers = [5, 6];
            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01E01E02.720p.HDTV-Newsarr\S01E05E06.mkv".AsOsAgnostic();

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_issues_from_the_same_season()
        {
            _localIssue.FileIssueInfo.SeasonNumbers = [2];
            _localIssue.FileIssueInfo.IssueNumbers = [1];

            _localIssue.FolderIssueInfo.FullSeason = true;
            _localIssue.FolderIssueInfo.SeasonNumbers = [1];
            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01.720p.HDTV-Newsarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_rejected_if_file_and_folder_do_not_have_issues_from_the_same_partial_season()
        {
            _localIssue.FileIssueInfo.SeasonNumbers = [2];
            _localIssue.FileIssueInfo.IssueNumbers = [1];

            _localIssue.FolderIssueInfo.SeasonNumbers = [1];
            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01.720p.HDTV-Newsarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_be_accepted_if_file_and_folder_have_issues_from_the_same_season()
        {
            _localIssue.FileIssueInfo.SeasonNumbers = [1];
            _localIssue.FileIssueInfo.IssueNumbers = [1];

            _localIssue.FolderIssueInfo.FullSeason = true;
            _localIssue.FolderIssueInfo.SeasonNumbers = [1];
            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];

            GivenIssues(_localIssue.FileIssueInfo, _localIssue.FileIssueInfo.IssueNumbers);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01.720p.HDTV-Newsarr\S01E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_both_file_and_folder_info_map_to_same_special()
        {
            var title = "Some.Special.S12E00.WEB-DL.1080p-GoodNightTV";
            var actualInfo = Parser.Parser.ParseTitle("Some.Special.S0E100.WEB-DL.1080p-GoodNightTV.mkv");

            var folderInfo = Parser.Parser.ParseTitle(title);
            var fileInfo = Parser.Parser.ParseTitle(title + ".mkv");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileInfo,
                FolderIssueInfo = folderInfo,
                Newspaper = new Tv.Newspaper
                {
                    Id = 1,
                    Title = "Some Special"
                }
            };

            GivenIssues(actualInfo, actualInfo.IssueNumbers);

            Mocker.GetMock<IParsingService>()
                .Setup(v => v.ParseSpecialIssueTitle(fileInfo, It.IsAny<string>(), 0, 0, null, 0, null))
                .Returns(actualInfo);

            Mocker.GetMock<IParsingService>()
                .Setup(v => v.ParseSpecialIssueTitle(folderInfo, It.IsAny<string>(), 0, 0, null, 0, null))
                .Returns(actualInfo);

            Subject.IsSatisfiedBy(localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_file_has_absolute_issue_number_and_folder_uses_standard()
        {
            _localIssue.FileIssueInfo.SeasonNumbers = [1];
            _localIssue.FileIssueInfo.AbsoluteIssueNumbers = [1];

            _localIssue.FolderIssueInfo.SeasonNumbers = [1];
            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];

            GivenIssues(_localIssue.FileIssueInfo, [1]);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01.720p.HDTV-Newsarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_be_accepted_if_scene_season_number_matches_but_season_number_does_not()
        {
            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01\S01E01.mkv".AsOsAgnostic();
            _localIssue.FolderIssueInfo.IssueNumbers = Array.Empty<int>();
            _localIssue.FolderIssueInfo.FullSeason = true;

            var issue = Builder<Issue>.CreateNew()
                .With(e => e.Id = (1 * 10) + 5)
                .With(e => e.SeasonNumber = 5)
                .With(e => e.SceneSeasonNumber = 1)
                .With(e => e.IssueNumber = 5)
                .Build();

            Mocker.GetMock<IParsingService>()
                .Setup(s => s.GetIssues(_localIssue.FileIssueInfo, It.IsAny<Newspaper>(), true, null))
                .Returns(new List<Issue> { issue });

            GivenIssues(_localIssue.FolderIssueInfo, [1, 2, 3, 4, 5]);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }
    }
}
