using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueRepositoryTests
{
    [TestFixture]
    public class IssuesWithFilesFixture : DbTest<IssueRepository, Issue>
    {
        private const int SERIES_ID = 1;
        private List<Issue> _issues;
        private List<IssueFile> _issueFiles;

        [SetUp]
        public void Setup()
        {
            _issueFiles = Builder<IssueFile>.CreateListOfSize(5)
                                                .All()
                                                .With(c => c.Quality = new QualityModel())
                                                .With(c => c.Languages = new List<Language> { Language.English })
                                                .BuildListOfNew();

            Db.InsertMany(_issueFiles);

            _issues = Builder<Issue>.CreateListOfSize(10)
                                        .All()
                                        .With(e => e.IssueFileId = 0)
                                        .With(e => e.NewspaperId = SERIES_ID)
                                        .BuildListOfNew()
                                        .ToList();

            for (var i = 0; i < _issueFiles.Count; i++)
            {
                _issues[i].IssueFileId = _issueFiles[i].Id;
            }

            Db.InsertMany(_issues);
        }

        [Test]
        public void should_only_get_files_that_have_issue_files()
        {
            var result = Subject.IssuesWithFiles(SERIES_ID);

            result.Should().OnlyContain(e => e.IssueFileId > 0);
            result.Should().HaveCount(_issueFiles.Count);
        }

        [Test]
        public void should_only_contain_issues_for_the_given_newspaper()
        {
            var issueFile = Builder<IssueFile>.CreateNew()
                                                  .With(f => f.RelativePath = "another path")
                                                  .With(c => c.Quality = new QualityModel())
                                                  .With(c => c.Languages = new List<Language> { Language.English })
                                                  .BuildNew();

            Db.Insert(issueFile);

            var issue = Builder<Issue>.CreateNew()
                                          .With(e => e.NewspaperId = SERIES_ID + 10)
                                          .With(e => e.IssueFileId = issueFile.Id)
                                          .BuildNew();

            Db.Insert(issue);

            Subject.IssuesWithFiles(issue.NewspaperId).Should().OnlyContain(e => e.NewspaperId == issue.NewspaperId);
        }

        [Test]
        public void should_have_issue_file_loaded()
        {
            Subject.IssuesWithFiles(SERIES_ID).Should().OnlyContain(e => e.IssueFile.IsLoaded);
        }
    }
}
