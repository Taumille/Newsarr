using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.IndexerSearch.Definitions;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class SingleIssueAgeDownloadDecisionFixture : CoreTest<SeasonPackOnlySpecification>
    {
        private RemoteIssue _parseResultMulti;
        private RemoteIssue _parseResultSingle;
        private Newspaper _newspaper;
        private List<Issue> _issues;
        private SeasonSearchCriteria _multiSearch;
        private ReleaseDecisionInformation _multiInfo;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                    .With(s => s.Seasons = Builder<Season>.CreateListOfSize(1).Build().ToList())
                                    .With(s => s.NewspaperType = NewspaperTypes.Standard)
                                    .Build();

            _issues = new List<Issue>();
            _issues.Add(CreateIssueStub(1, 400));
            _issues.Add(CreateIssueStub(2, 370));
            _issues.Add(CreateIssueStub(3, 340));
            _issues.Add(CreateIssueStub(4, 310));

            _multiSearch = new SeasonSearchCriteria();
            _multiSearch.Issues = _issues.ToList();
            _multiSearch.SeasonNumber = 1;
            _multiInfo = new ReleaseDecisionInformation(false, _multiSearch);

            _parseResultMulti = new RemoteIssue
            {
                Newspaper = _newspaper,
                Release = new ReleaseInfo(),
                ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)), FullSeason = true },
                Issues = _issues.ToList()
            };

            _parseResultSingle = new RemoteIssue
            {
                Newspaper = _newspaper,
                Release = new ReleaseInfo(),
                ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                Issues = new List<Issue>()
            };
        }

        private Issue CreateIssueStub(int number, int age)
        {
            return new Issue()
                   {
                        SeasonNumber = 1,
                        IssueNumber = number,
                        AirDateUtc = DateTime.UtcNow.AddDays(-age)
                   };
        }

        [TestCase(1, 200, false)]
        [TestCase(4, 200, false)]
        [TestCase(1, 600, true)]
        [TestCase(1, 365, true)]
        [TestCase(4, 365, true)]
        [TestCase(1, 0, true)]
        public void single_issue_release(int issue, int seasonSearchMaximumSingleIssueAge, bool expectedResult)
        {
            _parseResultSingle.Release.SeasonSearchMaximumSingleIssueAge = seasonSearchMaximumSingleIssueAge;
            _parseResultSingle.Issues.Clear();
            _parseResultSingle.Issues.Add(_issues.Find(e => e.IssueNumber == issue));

            Subject.IsSatisfiedBy(_parseResultSingle, _multiInfo).Accepted.Should().Be(expectedResult);
        }

        // should always accept all season packs
        [TestCase(200, true)]
        [TestCase(600, true)]
        [TestCase(365, true)]
        [TestCase(0, true)]
        public void multi_issue_release(int seasonSearchMaximumSingleIssueAge, bool expectedResult)
        {
            _parseResultMulti.Release.SeasonSearchMaximumSingleIssueAge = seasonSearchMaximumSingleIssueAge;

            Subject.IsSatisfiedBy(_parseResultMulti, _multiInfo).Accepted.Should().BeTrue();
        }
    }
}
