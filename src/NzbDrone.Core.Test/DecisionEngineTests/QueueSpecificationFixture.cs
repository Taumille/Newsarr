using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Download.TrackedDownloads;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Queue;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]
    public class QueueSpecificationFixture : CoreTest<QueueSpecification>
    {
        private Newspaper _newspaper;
        private Issue _issue;
        private RemoteIssue _remoteIssue;

        private Newspaper _otherNewspaper;
        private Issue _otherIssue;

        private ReleaseInfo _releaseInfo;

        [SetUp]
        public void Setup()
        {
            Mocker.Resolve<UpgradableSpecification>();

            CustomFormatsTestHelpers.GivenCustomFormats();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(e => e.QualityProfile = new QualityProfile
                                                                {
                                                                    UpgradeAllowed = true,
                                                                    Items = Qualities.QualityFixture.GetDefaultQualities(),
                                                                    FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(),
                                                                    MinFormatScore = 0
                                                                })
                                     .Build();

            _issue = Builder<Issue>.CreateNew()
                                       .With(e => e.NewspaperId = _newspaper.Id)
                                       .Build();

            _otherNewspaper = Builder<Newspaper>.CreateNew()
                                          .With(s => s.Id = 2)
                                          .Build();

            _otherIssue = Builder<Issue>.CreateNew()
                                            .With(e => e.NewspaperId = _otherNewspaper.Id)
                                            .With(e => e.Id = 2)
                                            .With(e => e.SeasonNumber = 2)
                                            .With(e => e.IssueNumber = 2)
                                            .Build();

            _releaseInfo = Builder<ReleaseInfo>.CreateNew()
                                               .Build();

            _remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                   .With(r => r.Newspaper = _newspaper)
                                                   .With(r => r.Issues = new List<Issue> { _issue })
                                                   .With(r => r.ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.DVD), Languages = new List<Language> { Language.Spanish } })
                                                   .With(r => r.CustomFormats = new List<CustomFormat>())
                                                   .Build();

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteIssue>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());
        }

        private void GivenEmptyQueue()
        {
            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(new List<Queue.Queue>());
        }

        private void GivenQueueFormats(List<CustomFormat> formats)
        {
            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(x => x.ParseCustomFormat(It.IsAny<RemoteIssue>(), It.IsAny<long>()))
                  .Returns(formats);
        }

        private void GivenQueue(IEnumerable<RemoteIssue> remoteIssues, TrackedDownloadState trackedDownloadState = TrackedDownloadState.Downloading)
        {
            var queue = remoteIssues.Select(remoteIssue => new Queue.Queue
            {
                RemoteIssue = remoteIssue,
                TrackedDownloadState = trackedDownloadState
            });

            Mocker.GetMock<IQueueService>()
                .Setup(s => s.GetQueue())
                .Returns(queue.ToList());
        }

        [Test]
        public void should_return_true_when_queue_is_empty()
        {
            GivenEmptyQueue();
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_newspaper_doesnt_match()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _otherNewspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_everything_is_the_same()
        {
            _newspaper.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                .With(r => r.Newspaper = _newspaper)
                .With(r => r.Issues = new List<Issue> { _issue })
                .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.Spanish }
                })
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .With(r => r.Release = _releaseInfo)
                .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower()
        {
            _newspaper.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.SDTV),
                                                                                           Languages = new List<Language> { Language.Spanish }
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_quality_in_queue_is_lower_but_language_is_higher()
        {
            _newspaper.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                      {
                                                          Quality = new QualityModel(Quality.SDTV),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_issue_doesnt_match()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _otherIssue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.DVD)
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_qualities_are_the_same_and_languages_are_the_same_with_higher_custom_format_score()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { new CustomFormat("My Format", new ResolutionSpecification { Value = (int)Resolution.R1080p }) { Id = 1 } };

            var lowFormat = new List<CustomFormat> { new CustomFormat("Bad Format", new ResolutionSpecification { Value = (int)Resolution.R1080p }) { Id = 2 } };

            CustomFormatsTestHelpers.GivenCustomFormats(_remoteIssue.CustomFormats.First(), lowFormat.First());

            _newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems("My Format");

            GivenQueueFormats(lowFormat);

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                .With(r => r.Newspaper = _newspaper)
                .With(r => r.Issues = new List<Issue> { _issue })
                .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.Spanish },
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = lowFormat)
                .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_when_qualities_are_the_same_and_languages_are_the_same()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.DVD),
                                                                                           Languages = new List<Language> { Language.Spanish },
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_in_queue_is_better()
        {
            _newspaper.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                                                       {
                                                                                           Quality = new QualityModel(Quality.HDTV720p),
                                                                                           Languages = new List<Language> { Language.English }
                                                                                       })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_matching_multi_issue_is_in_queue()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue, _otherIssue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_issue_has_one_issue_in_queue()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteIssue.Issues.Add(_otherIssue);

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_issue_is_already_in_queue()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue, _otherIssue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.English }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            _remoteIssue.Issues.Add(_otherIssue);

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_multi_part_issue_has_two_issues_in_queue()
        {
            var remoteIssues = Builder<RemoteIssue>.CreateListOfSize(2)
                                                       .All()
                                                       .With(r => r.Newspaper = _newspaper)
                                                       .With(r => r.CustomFormats = new List<CustomFormat>())
                                                       .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                                                        {
                                                                                            Quality =
                                                                                                new QualityModel(
                                                                                                Quality.HDTV720p),
                                                                                            Languages = new List<Language> { Language.English }
                                                                                        })
                                                       .With(r => r.Release = _releaseInfo)
                                                       .TheFirst(1)
                                                       .With(r => r.Issues = new List<Issue> { _issue })
                                                       .TheNext(1)
                                                       .With(r => r.Issues = new List<Issue> { _otherIssue })
                                                       .Build();

            _remoteIssue.Issues.Add(_otherIssue);
            GivenQueue(remoteIssues);
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_quality_in_queue_meets_cutoff()
        {
            _newspaper.QualityProfile.Value.Cutoff = _remoteIssue.ParsedIssueInfo.Quality.Quality.Id;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                                                      .With(r => r.Newspaper = _newspaper)
                                                      .With(r => r.Issues = new List<Issue> { _issue })
                                                      .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                                                      {
                                                          Quality = new QualityModel(Quality.HDTV720p),
                                                          Languages = new List<Language> { Language.Spanish }
                                                      })
                                                      .With(r => r.Release = _releaseInfo)
                                                      .With(r => r.CustomFormats = new List<CustomFormat>())
                                                      .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_are_the_same_language_is_better_and_upgrade_allowed_is_false_for_language_profile()
        {
            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                .With(r => r.Newspaper = _newspaper)
                .With(r => r.Issues = new List<Issue> { _issue })
                .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.English }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_when_quality_is_better_languages_are_the_same_and_upgrade_allowed_is_false_for_quality_profile()
        {
            _newspaper.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;
            _newspaper.QualityProfile.Value.UpgradeAllowed = false;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                .With(r => r.Newspaper = _newspaper)
                .With(r => r.Issues = new List<Issue> { _issue })
                .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                {
                    Quality = new QualityModel(Quality.Bluray1080p),
                    Languages = new List<Language> { Language.Spanish }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });
            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_everything_is_the_same_for_failed_pending()
        {
            _newspaper.QualityProfile.Value.Cutoff = Quality.Bluray1080p.Id;

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                .With(r => r.Newspaper = _newspaper)
                .With(r => r.Issues = new List<Issue> { _issue })
                .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                {
                    Quality = new QualityModel(Quality.DVD),
                    Languages = new List<Language> { Language.Spanish }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue }, TrackedDownloadState.FailedPending);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_same_quality_non_proper_in_queue_and_download_propers_is_do_not_upgrade()
        {
            _remoteIssue.ParsedIssueInfo.Quality = new QualityModel(Quality.HDTV720p, new Revision(2));
            _newspaper.QualityProfile.Value.Cutoff = _remoteIssue.ParsedIssueInfo.Quality.Quality.Id;

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotUpgrade);

            var remoteIssue = Builder<RemoteIssue>.CreateNew()
                .With(r => r.Newspaper = _newspaper)
                .With(r => r.Issues = new List<Issue> { _issue })
                .With(r => r.ParsedIssueInfo = new ParsedIssueInfo
                {
                    Quality = new QualityModel(Quality.HDTV720p),
                    Languages = new List<Language> { Language.English }
                })
                .With(r => r.Release = _releaseInfo)
                .With(r => r.CustomFormats = new List<CustomFormat>())
                .Build();

            GivenQueue(new List<RemoteIssue> { remoteIssue });

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }
    }
}
