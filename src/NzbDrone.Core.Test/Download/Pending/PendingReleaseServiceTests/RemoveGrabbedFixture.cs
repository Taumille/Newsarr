using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.DecisionEngine;
using NzbDrone.Core.Download;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Download.Pending.PendingReleaseServiceTests
{
    [TestFixture]
    public class RemoveGrabbedFixture : CoreTest<PendingReleaseService>
    {
        private DownloadDecision _temporarilyRejected;
        private Newspaper _newspaper;
        private Issue _issue;
        private QualityProfile _profile;
        private ReleaseInfo _release;
        private ParsedIssueInfo _parsedIssueInfo;
        private RemoteIssue _remoteIssue;
        private List<PendingRelease> _heldReleases;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .Build();

            _issue = Builder<Issue>.CreateNew()
                                       .Build();

            _profile = new QualityProfile
                       {
                           Name = "Test",
                           Cutoff = Quality.HDTV720p.Id,
                           Items = new List<QualityProfileQualityItem>
                                   {
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.HDTV720p },
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.WEBDL720p },
                                       new QualityProfileQualityItem { Allowed = true, Quality = Quality.Bluray720p }
                                   },
                       };

            _newspaper.QualityProfile = _profile;

            _release = Builder<ReleaseInfo>.CreateNew().Build();

            _parsedIssueInfo = Builder<ParsedIssueInfo>.CreateNew()
                                                           .With(h => h.Quality = new QualityModel(Quality.HDTV720p))
                                                           .With(h => h.AirDate = null)
                                                           .Build();

            _remoteIssue = new RemoteIssue();
            _remoteIssue.Issues = new List<Issue> { _issue };
            _remoteIssue.Newspaper = _newspaper;
            _remoteIssue.ParsedIssueInfo = _parsedIssueInfo;
            _remoteIssue.Release = _release;

            _temporarilyRejected = new DownloadDecision(_remoteIssue, new DownloadRejection(DownloadRejectionReason.MinimumAgeDelay, "Temp Rejected", RejectionType.Temporary));

            _heldReleases = new List<PendingRelease>();

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.All())
                  .Returns(_heldReleases);

            Mocker.GetMock<IPendingReleaseRepository>()
                  .Setup(s => s.AllByNewspaperId(It.IsAny<int>()))
                  .Returns<int>(i => _heldReleases.Where(v => v.NewspaperId == i).ToList());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<int>()))
                  .Returns(_newspaper);

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Newspaper> { _newspaper });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.Map(It.IsAny<ParsedIssueInfo>(), It.IsAny<Newspaper>()))
                  .Returns(new RemoteIssue { Issues = new List<Issue> { _issue } });

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetIssues(It.IsAny<ParsedIssueInfo>(), _newspaper, true, null))
                  .Returns(new List<Issue> { _issue });

            Mocker.GetMock<IPrioritizeDownloadDecision>()
                  .Setup(s => s.PrioritizeDecisions(It.IsAny<List<DownloadDecision>>()))
                  .Returns((List<DownloadDecision> d) => d);
        }

        private void GivenHeldRelease(QualityModel quality)
        {
            var parsedIssueInfo = _parsedIssueInfo.JsonClone();
            parsedIssueInfo.Quality = quality;

            var heldReleases = Builder<PendingRelease>.CreateListOfSize(1)
                                                   .All()
                                                   .With(h => h.NewspaperId = _newspaper.Id)
                                                   .With(h => h.Release = _release.JsonClone())
                                                   .With(h => h.ParsedIssueInfo = parsedIssueInfo)
                                                   .Build();

            _heldReleases.AddRange(heldReleases);
        }

        private void InitializeReleases()
        {
            Subject.Handle(new ApplicationStartedEvent());
        }

        [Test]
        public void should_delete_if_the_grabbed_quality_is_the_same()
        {
            GivenHeldRelease(_parsedIssueInfo.Quality);

            InitializeReleases();
            Subject.Handle(new IssueGrabbedEvent(_remoteIssue));

            VerifyDelete();
        }

        [Test]
        public void should_delete_if_the_grabbed_quality_is_the_higher()
        {
            GivenHeldRelease(new QualityModel(Quality.SDTV));

            InitializeReleases();
            Subject.Handle(new IssueGrabbedEvent(_remoteIssue));

            VerifyDelete();
        }

        [Test]
        public void should_not_delete_if_the_grabbed_quality_is_the_lower()
        {
            GivenHeldRelease(new QualityModel(Quality.Bluray720p));

            InitializeReleases();
            Subject.Handle(new IssueGrabbedEvent(_remoteIssue));

            VerifyNoDelete();
        }

        private void VerifyDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Once());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }

        private void VerifyNoDelete()
        {
            Mocker.GetMock<IPendingReleaseRepository>()
                .Verify(v => v.Delete(It.IsAny<PendingRelease>()), Times.Never());

            Mocker.GetMock<IEventAggregator>()
                .Verify(v => v.PublishEvent(It.IsAny<PendingReleasesUpdatedEvent>()), Times.Exactly(2));
        }
    }
}
