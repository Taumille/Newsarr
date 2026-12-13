using System;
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
                                                                               .Build())
                                                 .With(l => l.FolderIssueInfo =
                                                     Builder<ParsedIssueInfo>.CreateNew()
                                                                               .With(p => p.IssueNumbers = [1])
                                                                               .Build())
                                                 .Build();
        }

        private void GivenIssues(ParsedIssueInfo parsedIssueInfo, int[] issueNumbers)
        {
            var issues = issueNumbers.Select(n =>
                Builder<Issue>.CreateNew()
                                .With(e => e.Id = n)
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
        public void should_be_accepted_if_file_has_absolute_issue_number_and_folder_uses_standard()
        {
            _localIssue.FileIssueInfo.AbsoluteIssueNumbers = [1];

            _localIssue.FolderIssueInfo.IssueNumbers = [1, 2];

            GivenIssues(_localIssue.FileIssueInfo, [1]);
            GivenIssues(_localIssue.FolderIssueInfo, _localIssue.FolderIssueInfo.IssueNumbers);

            _localIssue.Path = @"C:\Test\Unsorted\Newspaper.Title.S01.720p.HDTV-Newsarr\S02E01.mkv".AsOsAgnostic();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }
    }
}
