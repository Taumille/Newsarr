using System.Collections.Generic;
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
    public class IssuesRepositoryReadFixture : DbTest<IssueRepository, Issue>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Runtime = 30)
                                        .BuildNew();

            Db.Insert(_newspaper);
        }

        [Test]
        public void should_get_issues_by_file()
        {
            var issueFile = Builder<IssueFile>.CreateNew()
                .With(h => h.Quality = new QualityModel())
                .With(h => h.Languages = new List<Language> { Language.English })
                .BuildNew();

            Db.Insert(issueFile);

            var issue = Builder<Issue>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.NewspaperId = _newspaper.Id)
                                        .With(e => e.IssueFileId = issueFile.Id)
                                        .BuildListOfNew();

            Db.InsertMany(issue);

            var issues = Subject.GetIssueByFileId(issueFile.Id);
            issues.Should().HaveCount(2);
        }
    }
}
