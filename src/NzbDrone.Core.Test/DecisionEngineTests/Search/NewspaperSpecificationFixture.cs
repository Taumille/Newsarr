using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications.Search;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.DecisionEngineTests.Search
{
    [TestFixture]
    public class NewspaperSpecificationFixture : TestBase<NewspaperSpecification>
    {
        private Newspaper _newspaper1;
        private Newspaper _newspaper2;
        private RemoteIssue _remoteIssue = new();
        private SearchCriteriaBase _searchCriteria = new SingleIssueSearchCriteria();
        private ReleaseDecisionInformation _information;

        [SetUp]
        public void Setup()
        {
            _newspaper1 = Builder<Newspaper>.CreateNew().With(s => s.Id = 1).Build();
            _newspaper2 = Builder<Newspaper>.CreateNew().With(s => s.Id = 2).Build();

            _remoteIssue.Newspaper = _newspaper1;
            _information = new ReleaseDecisionInformation(false, _searchCriteria);
        }

        [Test]
        public void should_return_false_if_newspaper_doesnt_match()
        {
            _searchCriteria.Newspaper = _newspaper2;

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_newspaper_ids_match()
        {
            _searchCriteria.Newspaper = _newspaper1;

            Subject.IsSatisfiedBy(_remoteIssue, _information).Accepted.Should().BeTrue();
        }
    }
}
