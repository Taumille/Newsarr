using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SameIssuesSpecificationFixture : CoreTest<SameIssuesSpecification>
    {
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _issues = Builder<Issue>.CreateListOfSize(2)
                                        .All()
                                        .With(e => e.IssueFileId = 1)
                                        .BuildList();
        }

        private void GivenIssuesInFile(List<Issue> issues)
        {
            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesByFileId(It.IsAny<int>()))
                  .Returns(issues);
        }

        [Test]
        public void should_not_upgrade_when_new_release_contains_less_issues()
        {
            GivenIssuesInFile(_issues);

            Subject.IsSatisfiedBy(new List<Issue> { _issues.First() }).Should().BeFalse();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_more_issues()
        {
            GivenIssuesInFile(new List<Issue> { _issues.First() });

            Subject.IsSatisfiedBy(_issues).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_new_release_contains_the_same_issues()
        {
            GivenIssuesInFile(_issues);

            Subject.IsSatisfiedBy(_issues).Should().BeTrue();
        }

        [Test]
        public void should_upgrade_when_release_contains_the_same_issues_as_multiple_files()
        {
            var issues = Builder<Issue>.CreateListOfSize(2)
                                           .BuildList();

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesByFileId(issues.First().IssueFileId))
                  .Returns(new List<Issue> { issues.First() });

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssuesByFileId(issues.Last().IssueFileId))
                  .Returns(new List<Issue> { issues.Last() });

            Subject.IsSatisfiedBy(issues).Should().BeTrue();
        }
    }
}
