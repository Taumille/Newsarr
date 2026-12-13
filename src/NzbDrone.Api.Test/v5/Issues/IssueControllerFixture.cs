using System.Collections.Generic;
using FluentAssertions;
using Microsoft.AspNetCore.Http.HttpResults;
using Newsarr.Api.V5.Issues;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Api.Test.v5.Issues
{
    [TestFixture]
    public class IssueControllerFixture : TestBase<IssueController>
    {
        private Issue _issue;

        [SetUp]
        public void Setup()
        {
            _issue = new Issue
            {
                Id = 1,
                NewspaperId = 1,
                IssueFileId = 2,
                IssueFile = new LazyLoaded<IssueFile>(null),
                Newspaper = new Newspaper { Id = 1 }
            };
        }

        [Test]
        public void should_return_issues_without_file_when_issue_file_was_deleted()
        {
            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssueByNewspaper(1))
                  .Returns(new List<Issue> { _issue });

            var result = Subject.GetIssues(1, null, new List<int>(), null, new[] { IssueSubresource.IssueFile });

            var issues = result.Result.Should().BeOfType<Ok<List<IssueResource>>>().Subject.Value;
            issues.Should().ContainSingle().Which.IssueFile.Should().BeNull();
        }

        [Test]
        public void should_return_issue_without_file_when_issue_file_was_deleted()
        {
            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssue(1))
                  .Returns(_issue);

            var result = Subject.GetResourceByIdWithErrorHandler(1);

            result.Result.Should().BeOfType<Ok<IssueResource>>().Subject.Value.IssueFile.Should().BeNull();
        }
    }
}
