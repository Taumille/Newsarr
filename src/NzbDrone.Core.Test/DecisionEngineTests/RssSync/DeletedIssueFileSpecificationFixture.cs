using System;
using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.RssSync;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.RssSync
{
    [TestFixture]
    public class DeletedIssueFileSpecificationFixture : CoreTest<DeletedIssueFileSpecification>
    {
        private RemoteIssue _parseResultMulti;
        private RemoteIssue _parseResultSingle;
        private IssueFile _firstFile;
        private IssueFile _secondFile;

        [SetUp]
        public void Setup()
        {
            _firstFile = new IssueFile
            {
                Id = 1,
                RelativePath = "My.Newspaper.S01E01.mkv",
                Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                DateAdded = DateTime.Now
            };
            _secondFile = new IssueFile
            {
                Id = 2,
                RelativePath = "My.Newspaper.S01E02.mkv",
                Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                DateAdded = DateTime.Now
            };

            var singleIssueList = new List<Issue> { new Issue { IssueFile = _firstFile, IssueFileId = 1 } };
            var doubleIssueList = new List<Issue>
            {
                new Issue { IssueFile = _firstFile, IssueFileId = 1 },
                new Issue { IssueFile = _secondFile, IssueFileId = 2 }
            };

            var fakeNewspaper = Builder<Newspaper>.CreateNew()
                         .With(c => c.QualityProfile = new QualityProfile { Cutoff = Quality.Bluray1080p.Id })
                         .With(c => c.Path = @"C:\Newspaper\My.Newspaper".AsOsAgnostic())
                         .Build();

            _parseResultMulti = new RemoteIssue
            {
                Newspaper = fakeNewspaper,
                ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.DVD, new Revision(version: 2)) },
                Issues = doubleIssueList
            };

            _parseResultSingle = new RemoteIssue
            {
                Newspaper = fakeNewspaper,
                ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.DVD, new Revision(version: 2)) },
                Issues = singleIssueList
            };

            GivenUnmonitorDeletedIssues(true);
        }

        private void GivenUnmonitorDeletedIssues(bool enabled)
        {
            Mocker.GetMock<IConfigService>()
                  .SetupGet(v => v.AutoUnmonitorPreviouslyDownloadedIssues)
                  .Returns(enabled);
        }

        private void WithExistingFile(IssueFile issueFile)
        {
            var path = Path.Combine(@"C:\Newspaper\My.Newspaper".AsOsAgnostic(), issueFile.RelativePath);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(path))
                  .Returns(true);
        }

        [Test]
        public void should_return_true_when_unmonitor_deleted_episdes_is_off()
        {
            GivenUnmonitorDeletedIssues(false);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_searching()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new ReleaseDecisionInformation(false, new SingleIssueSearchCriteria())).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_file_exists()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_file_is_missing()
        {
            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_both_of_multiple_issue_exist()
        {
            WithExistingFile(_firstFile);
            WithExistingFile(_secondFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_one_of_multiple_issue_is_missing()
        {
            WithExistingFile(_firstFile);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().BeFalse();
        }
    }
}
