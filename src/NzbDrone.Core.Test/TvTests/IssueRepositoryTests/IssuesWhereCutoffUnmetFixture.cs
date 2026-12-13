using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.IssueRepositoryTests
{
    [TestFixture]
    public class IssuesWhereCutoffUnmetFixture : DbTest<IssueRepository, Issue>
    {
        private Newspaper _monitoredNewspaper;
        private Newspaper _unmonitoredNewspaper;
        private PagingSpec<Issue> _pagingSpec;
        private List<QualitiesBelowCutoff> _qualitiesBelowCutoff;
        private List<Issue> _unairedIssues;

        [SetUp]
        public void Setup()
        {
            var profile = new QualityProfile
            {
                Id = 1,
                Cutoff = Quality.WEBDL480p.Id,
                Items = new List<QualityProfileQualityItem>
                {
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.SDTV },
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.WEBDL480p },
                    new QualityProfileQualityItem { Allowed = true, Quality = Quality.RAWHD }
                }
            };

            _monitoredNewspaper = Builder<Newspaper>.CreateNew()
                                              .With(s => s.TvRageId = RandomNumber)
                                              .With(s => s.Runtime = 30)
                                              .With(s => s.Monitored = true)
                                              .With(s => s.TitleSlug = "Title3")
                                              .With(s => s.QualityProfileId = profile.Id)
                                              .With(s => s.Tags = new HashSet<int> { 10, 20 })
                                              .BuildNew();

            _unmonitoredNewspaper = Builder<Newspaper>.CreateNew()
                                                .With(s => s.TvdbId = RandomNumber)
                                                .With(s => s.Runtime = 30)
                                                .With(s => s.Monitored = false)
                                                .With(s => s.TitleSlug = "Title2")
                                                .With(s => s.QualityProfileId = profile.Id)
                                                .With(s => s.Tags = new HashSet<int> { 30 })
                                                .BuildNew();

            _monitoredNewspaper.Id = Db.Insert(_monitoredNewspaper).Id;
            _unmonitoredNewspaper.Id = Db.Insert(_unmonitoredNewspaper).Id;

            _pagingSpec = new PagingSpec<Issue>
                              {
                                  Page = 1,
                                  PageSize = 10,
                                  SortKey = "AirDate",
                                  SortDirection = SortDirection.Ascending
                              };

            _qualitiesBelowCutoff = new List<QualitiesBelowCutoff>
                                    {
                                        new QualitiesBelowCutoff(profile.Id, new[] { Quality.SDTV.Id })
                                    };

            var qualityMetLanguageUnmet = new IssueFile { RelativePath = "a", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.English } };
            var qualityMetLanguageMet = new IssueFile { RelativePath = "b", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.Spanish } };
            var qualityMetLanguageExceed = new IssueFile { RelativePath = "c", Quality = new QualityModel { Quality = Quality.WEBDL480p }, Languages = new List<Language> { Language.French } };
            var qualityUnmetLanguageUnmet = new IssueFile { RelativePath = "d", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.English } };
            var qualityUnmetLanguageMet = new IssueFile { RelativePath = "e", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.Spanish } };
            var qualityUnmetLanguageExceed = new IssueFile { RelativePath = "f", Quality = new QualityModel { Quality = Quality.SDTV }, Languages = new List<Language> { Language.French } };
            var qualityRawHDLanguageUnmet = new IssueFile { RelativePath = "g", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.English } };
            var qualityRawHDLanguageMet = new IssueFile { RelativePath = "h", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.Spanish } };
            var qualityRawHDLanguageExceed = new IssueFile { RelativePath = "i", Quality = new QualityModel { Quality = Quality.RAWHD }, Languages = new List<Language> { Language.French } };

            var fileRepository = Mocker.Resolve<MediaFileRepository>();

            qualityMetLanguageUnmet = fileRepository.Insert(qualityMetLanguageUnmet);
            qualityMetLanguageMet = fileRepository.Insert(qualityMetLanguageMet);
            qualityMetLanguageExceed = fileRepository.Insert(qualityMetLanguageExceed);
            qualityUnmetLanguageUnmet = fileRepository.Insert(qualityUnmetLanguageUnmet);
            qualityUnmetLanguageMet = fileRepository.Insert(qualityUnmetLanguageMet);
            qualityUnmetLanguageExceed = fileRepository.Insert(qualityUnmetLanguageExceed);
            qualityRawHDLanguageUnmet = fileRepository.Insert(qualityRawHDLanguageUnmet);
            qualityRawHDLanguageMet = fileRepository.Insert(qualityRawHDLanguageMet);
            qualityRawHDLanguageExceed = fileRepository.Insert(qualityRawHDLanguageExceed);

            var monitoredNewspaperIssues = Builder<Issue>.CreateListOfSize(4)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.NewspaperId = _monitoredNewspaper.Id)
                                           .With(e => e.AirDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.IssueFileId = qualityUnmetLanguageUnmet.Id)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .With(e => e.IssueFileId = qualityMetLanguageMet.Id)
                                           .TheNext(1)
                                           .With(e => e.IssueFileId = qualityRawHDLanguageExceed.Id)
                                           .TheLast(1)
                                           .With(e => e.SeasonNumber = 0)
                                           .Build();

            var unmonitoredNewspaperIssues = Builder<Issue>.CreateListOfSize(3)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.NewspaperId = _unmonitoredNewspaper.Id)
                                           .With(e => e.AirDateUtc = DateTime.Now.AddDays(-5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.IssueFileId = qualityRawHDLanguageUnmet.Id)
                                           .TheFirst(1)
                                           .With(e => e.Monitored = false)
                                           .With(e => e.IssueFileId = qualityMetLanguageMet.Id)
                                           .TheLast(1)
                                           .With(e => e.SeasonNumber = 0)
                                           .Build();

            _unairedIssues             = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.Id = 0)
                                           .With(e => e.NewspaperId = _monitoredNewspaper.Id)
                                           .With(e => e.AirDateUtc = DateTime.Now.AddDays(5))
                                           .With(e => e.Monitored = true)
                                           .With(e => e.IssueFileId = qualityUnmetLanguageUnmet.Id)
                                           .Build()
                                           .ToList();

            Db.InsertMany(monitoredNewspaperIssues);
            Db.InsertMany(unmonitoredNewspaperIssues);
        }

        private void GivenMonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == true && e.Newspaper.Monitored == true);
        }

        private void GivenUnmonitoredFilterExpression()
        {
            _pagingSpec.FilterExpressions.Add(e => e.Monitored == false || e.Newspaper.Monitored == false);
        }

        [Test]
        public void should_include_issues_where_cutoff_has_not_be_met()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.IssueFile.Value.Quality.Quality == Quality.SDTV);
        }

        [Test]
        public void should_only_contain_monitored_issues()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.Monitored);
        }

        [Test]
        public void should_only_contain_issue_with_monitored_newspaper()
        {
            GivenMonitoredFilterExpression();

            var spec = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(1);
            spec.Records.Should().OnlyContain(e => e.Newspaper.Monitored);
        }

        [Test]
        public void should_contain_unaired_issues_if_file_does_not_meet_cutoff()
        {
            Db.InsertMany(_unairedIssues);

            GivenMonitoredFilterExpression();

            var spec = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false);

            spec.Records.Should().HaveCount(2);
            spec.Records.Should().OnlyContain(e => e.Newspaper.Monitored);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_newspaper_tags()
        {
            GivenMonitoredFilterExpression();

            var result = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, new HashSet<int> { 10 });

            result.Records.Should().NotBeEmpty();
            result.Records.Should().OnlyContain(e => e.NewspaperId == _monitoredNewspaper.Id);
        }

        [Test]
        public void should_filter_cutoff_unmet_by_quality()
        {
            GivenMonitoredFilterExpression();

            var result = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, null, new List<int> { Quality.SDTV.Id });

            result.Records.Should().NotBeEmpty();
            result.Records.Should().OnlyContain(e => e.IssueFile.Value.Quality.Quality == Quality.SDTV);
        }

        [Test]
        public void should_ignore_empty_filter_arrays()
        {
            GivenMonitoredFilterExpression();

            var withEmpty = Subject.IssuesWhereCutoffUnmet(_pagingSpec, _qualitiesBelowCutoff, false, new HashSet<int>(), new List<int>());

            var freshSpec = new PagingSpec<Issue>
            {
                Page = 1,
                PageSize = 10,
                SortKey = "AirDate",
                SortDirection = SortDirection.Ascending
            };
            freshSpec.FilterExpressions.Add(e => e.Monitored == true && e.Newspaper.Monitored == true);
            var withNull = Subject.IssuesWhereCutoffUnmet(freshSpec, _qualitiesBelowCutoff, false, null, null);

            withEmpty.TotalRecords.Should().Be(withNull.TotalRecords);
        }
    }
}
