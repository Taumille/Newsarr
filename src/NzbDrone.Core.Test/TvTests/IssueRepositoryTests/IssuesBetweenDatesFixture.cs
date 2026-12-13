using System;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueRepositoryTests
{
    [TestFixture]
    public class IssuesBetweenDatesFixture : DbTest<IssueRepository, Issue>
    {
        [SetUp]
        public void Setup()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Id = 0)
                                        .With(s => s.Runtime = 30)
                                        .With(s => s.Monitored = true)
                                        .Build();

            newspaper.Id = Db.Insert(newspaper).Id;

            var issue = Builder<Issue>.CreateNew()
                                          .With(e => e.Id = 0)
                                          .With(e => e.NewspaperId = newspaper.Id)
                                          .With(e => e.Monitored = true)
                                          .Build();

            Db.Insert(issue);
        }

        [Test]
        public void should_get_issues()
        {
            var issues = Subject.IssuesBetweenDates(DateTime.Today.AddDays(-1), DateTime.Today.AddDays(3), false, true);
            issues.Should().HaveCount(1);
        }
    }
}
