using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class AcceptableSizeSpecificationFixture : CoreTest<AcceptableSizeSpecification>
    {
        private RemoteIssue _parseResultMultiSet;
        private RemoteIssue _parseResultMulti;
        private RemoteIssue _parseResultSingle;
        private Newspaper _newspaper;
        private List<Issue> _issues;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                    .With(s => s.Seasons = Builder<Season>.CreateListOfSize(2).Build().ToList())
                                    .With(c => c.QualityProfile = (LazyLoaded<QualityProfile>)new QualityProfile
                                    {
                                        Cutoff = Quality.SDTV.Id, Items = new List<QualityProfileQualityItem>
                                        {
                                            new QualityProfileQualityItem
                                            {
                                                Quality = Quality.SDTV,
                                                MinSize = 2,
                                                MaxSize = 10
                                            },
                                            new QualityProfileQualityItem
                                            {
                                                Quality = Quality.RAWHD,
                                                MinSize = 2,
                                                MaxSize = null
                                            },
                                            new QualityProfileQualityItem
                                            {
                                                Name = "WEB 720p",
                                                Items = new List<QualityProfileQualityItem>
                                                {
                                                    new QualityProfileQualityItem
                                                    {
                                                        Quality = Quality.WEBDL720p,
                                                        MinSize = 2,
                                                        MaxSize = 20,
                                                    },
                                                    new QualityProfileQualityItem
                                                    {
                                                        Quality = Quality.WEBRip720p,
                                                        MinSize = 2,
                                                        MaxSize = 20,
                                                    }
                                                }
                                            }
                                        }
                                    })
                                    .Build();

            _issues = Builder<Issue>.CreateListOfSize(10)
                .All()
                .With(s => s.SeasonNumber = 1)
                .With(s => s.Runtime = 30)
                .BuildList();

            _parseResultMultiSet = new RemoteIssue
                                    {
                                        Newspaper = _newspaper,
                                        Release = new ReleaseInfo(),
                                        ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                                        Issues = Builder<Issue>.CreateListOfSize(6)
                                            .All()
                                            .With(s => s.SeasonNumber = 1)
                                            .With(s => s.Runtime = 30)
                                            .BuildList()
                                    };

            _parseResultMulti = new RemoteIssue
                                    {
                                        Newspaper = _newspaper,
                                        Release = new ReleaseInfo(),
                                        ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                                        Issues = Builder<Issue>.CreateListOfSize(2)
                                            .All()
                                            .With(s => s.SeasonNumber = 1)
                                            .With(s => s.Runtime = 30)
                                            .BuildList()
                                    };

            _parseResultSingle = new RemoteIssue
                                    {
                                        Newspaper = _newspaper,
                                        Release = new ReleaseInfo(),
                                        ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.SDTV, new Revision(version: 2)) },
                                        Issues = new List<Issue>
                                        {
                                            Builder<Issue>.CreateNew()
                                                .With(s => s.SeasonNumber = 1)
                                                .With(s => s.IssueNumber = 1)
                                                .With(s => s.Runtime = 30)
                                                .Build()
                                        }
                                    };

            Mocker.GetMock<IQualityDefinitionService>()
                .Setup(v => v.Get(It.IsAny<Quality>()))
                .Returns<Quality>(v => Quality.DefaultQualityDefinitions.First(c => c.Quality == v));

            Mocker.GetMock<IIssueService>().Setup(
                s => s.GetIssuesBySeason(It.IsAny<int>(), It.IsAny<int>()))
                .Returns(_issues);
        }

        private void WithSize(int? minSize, int? maxSize)
        {
            _newspaper.QualityProfile.Value.Items[0].MinSize = minSize;
            _newspaper.QualityProfile.Value.Items[0].MaxSize = maxSize;
        }

        [TestCase(30, 50, false)]
        [TestCase(30, 250, true)]
        [TestCase(30, 500, false)]
        [TestCase(60, 100, false)]
        [TestCase(60, 500, true)]
        [TestCase(60, 1000, false)]
        public void single_issue(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _newspaper.Runtime = runtime;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Issues.First().Id = 5;
            _parseResultSingle.Issues.First().Runtime = runtime;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 250, true)]
        [TestCase(30, 1000, false)]
        [TestCase(60, 250, true)]
        [TestCase(60, 2000, false)]
        public void should_return_expected_result_for_first_issue_of_season(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _newspaper.Runtime = runtime;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Issues.First().Id = _issues.First().Id;
            _parseResultSingle.Issues.First().Runtime = _issues.First().Runtime;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 250, true)]
        [TestCase(30, 1000, false)]
        [TestCase(60, 250, true)]
        [TestCase(60, 2000, false)]
        public void should_return_expected_result_for_last_issue_of_season(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _newspaper.Runtime = runtime;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultSingle.Issues.First().Id = _issues.Last().Id;
            _parseResultSingle.Issues.First().Runtime = _issues.First().Runtime;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 50 * 2, false)]
        [TestCase(30, 250 * 2, true)]
        [TestCase(30, 500 * 2, false)]
        [TestCase(60, 100 * 2, false)]
        [TestCase(60, 500 * 2, true)]
        [TestCase(60, 1000 * 2, false)]
        public void multi_issue(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _newspaper.Runtime = runtime;
            _parseResultMulti.Newspaper = _newspaper;
            _parseResultMulti.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultMulti.Issues.ForEach(e => e.Runtime = runtime);

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(expectedResult);
        }

        [TestCase(30, 50 * 6, false)]
        [TestCase(30, 250 * 6, true)]
        [TestCase(30, 500 * 6, false)]
        [TestCase(60, 100 * 6, false)]
        [TestCase(60, 500 * 6, true)]
        [TestCase(60, 1000 * 6, false)]
        public void multiset_issue(int runtime, int sizeInMegaBytes, bool expectedResult)
        {
            _newspaper.Runtime = runtime;
            _parseResultMultiSet.Newspaper = _newspaper;
            _parseResultMultiSet.Release.Size = sizeInMegaBytes.Megabytes();
            _parseResultMultiSet.Issues.ForEach(e => e.Runtime = runtime);

            Subject.IsSatisfiedBy(_parseResultMultiSet, new()).Accepted.Should().Be(expectedResult);
        }

        [Test]
        public void should_return_true_if_size_is_zero()
        {
            WithSize(10, 20);

            _newspaper.Runtime = 30;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = 0;
            _parseResultSingle.Issues.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_unlimited_30_minute()
        {
            WithSize(2, null);

            _newspaper.Runtime = 30;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = 18457280000;
            _parseResultSingle.Issues.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_unlimited_60_minute()
        {
            WithSize(2, null);

            _newspaper.Runtime = 60;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = 36857280000;
            _parseResultSingle.Issues.First().Runtime = 60;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_treat_daily_newspaper_as_single_issue()
        {
            _newspaper.Runtime = 60;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Newspaper.NewspaperType = NewspaperTypes.Daily;
            _parseResultSingle.Release.Size = 300.Megabytes();
            _parseResultSingle.Issues.First().Runtime = 60;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_use_grouped_quality_limits()
        {
            _parseResultSingle.ParsedIssueInfo.Quality = new QualityModel(Quality.WEBDL720p);

            _newspaper.Runtime = 30;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Newspaper.NewspaperType = NewspaperTypes.Daily;
            _parseResultSingle.Release.Size = 500.Megabytes();
            _parseResultSingle.Issues.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_RAWHD()
        {
            _parseResultSingle.ParsedIssueInfo.Quality = new QualityModel(Quality.RAWHD);

            _newspaper.Runtime = 45;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Newspaper.NewspaperType = NewspaperTypes.Daily;
            _parseResultSingle.Release.Size = 8000.Megabytes();
            _parseResultSingle.Issues.First().Runtime = 30;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_for_special()
        {
            _parseResultSingle.ParsedIssueInfo.Special = true;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_newspaper_runtime_is_zero_and_single_issue_is_not_from_first_season()
        {
            _newspaper.Runtime = 0;
            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Issues.First().Id = 5;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Issues.First().SeasonNumber = 2;
            _parseResultSingle.Issues.First().Runtime = 0;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(false);
        }

        [Test]
        public void should_return_false_if_newspaper_runtime_is_zero_and_single_issue_aired_more_than_24_hours_after_first_aired_issue()
        {
            _newspaper.Runtime = 0;

            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Issues.First().Id = 5;
            _parseResultSingle.Issues.First().SeasonNumber = 1;
            _parseResultSingle.Issues.First().IssueNumber = 2;
            _parseResultSingle.Issues.First().AirDateUtc = _issues.First().AirDateUtc.Value.AddDays(7);
            _parseResultSingle.Issues.First().Runtime = 0;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(false);
        }

        [Test]
        public void should_return_true_if_newspaper_runtime_is_zero_and_single_issue_aired_less_than_24_hours_after_first_aired_issue()
        {
            _newspaper.Runtime = 0;

            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Issues.First().Id = 5;
            _parseResultSingle.Issues.First().SeasonNumber = 1;
            _parseResultSingle.Issues.First().IssueNumber = 2;
            _parseResultSingle.Issues.First().AirDateUtc = _issues.First().AirDateUtc.Value.AddHours(1);
            _parseResultSingle.Issues.First().Runtime = 0;

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(true);
        }

        [Test]
        public void should_return_false_if_newspaper_runtime_is_zero_and_multi_issue_is_not_from_first_season()
        {
            _newspaper.Runtime = 0;
            _parseResultMulti.Newspaper = _newspaper;
            _parseResultMulti.Release.Size = 200.Megabytes();
            _parseResultMulti.Issues.ForEach(e =>
            {
                e.SeasonNumber = 2;
                e.Runtime = 0;
            });

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(false);
        }

        [Test]
        public void should_return_false_if_newspaper_runtime_is_zero_and_multi_issue_aired_more_than_24_hours_after_first_aired_issue()
        {
            var airDateUtc = _issues.First().AirDateUtc.Value.AddDays(7);

            _newspaper.Runtime = 0;

            _parseResultMulti.Newspaper = _newspaper;
            _parseResultMulti.Release.Size = 200.Megabytes();
            _parseResultMulti.Issues.ForEach(e =>
            {
                e.SeasonNumber = 1;
                e.AirDateUtc = airDateUtc;
                e.Runtime = 0;
            });

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(false);
        }

        [Test]
        public void should_return_true_if_newspaper_runtime_is_zero_and_multi_issue_aired_less_than_24_hours_after_first_aired_issue()
        {
            var airDateUtc = _issues.First().AirDateUtc.Value.AddHours(1);

            _newspaper.Runtime = 0;

            _parseResultMulti.Newspaper = _newspaper;
            _parseResultMulti.Release.Size = 200.Megabytes();
            _parseResultMulti.Issues.ForEach(e =>
            {
                e.SeasonNumber = 1;
                e.AirDateUtc = airDateUtc;
                e.Runtime = 0;
            });

            Subject.IsSatisfiedBy(_parseResultMulti, new()).Accepted.Should().Be(true);
        }

        [Test]
        public void should_use_newspaper_runtime_if_issue_runtime_is_not_set()
        {
            var airDateUtc = _issues.First().AirDateUtc.Value.AddHours(1);

            _newspaper.Runtime = 30;

            _parseResultSingle.Newspaper = _newspaper;
            _parseResultSingle.Release.Size = 200.Megabytes();
            _parseResultSingle.Issues.ForEach(e =>
            {
                e.SeasonNumber = 1;
                e.AirDateUtc = airDateUtc;
                e.Runtime = 0;
            });

            Subject.IsSatisfiedBy(_parseResultSingle, new()).Accepted.Should().Be(true);
        }
    }
}
