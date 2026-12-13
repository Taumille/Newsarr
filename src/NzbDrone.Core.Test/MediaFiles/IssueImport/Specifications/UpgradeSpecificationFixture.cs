using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class UpgradeSpecificationFixture : CoreTest<UpgradeSpecification>
    {
        private Newspaper _newspaper;
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.NewspaperType = NewspaperTypes.Standard)
                                     .With(e => e.QualityProfile = new QualityProfile
                                        {
                                            Items = Qualities.QualityFixture.GetDefaultQualities(),
                                        })
                                     .Build();

            _localIssue = new LocalIssue
                                {
                                    Path = @"C:\Test\30 Rock\30.rock.s01e01.avi",
                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                    Languages = new List<Language> { Language.Spanish },
                                    Newspaper = _newspaper
                                };
        }

        [Test]
        public void should_return_true_if_no_existing_issueFile()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 0)
                                                     .With(e => e.IssueFile = null)
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_no_existing_issueFile_for_multi_issues()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 0)
                                                     .With(e => e.IssueFile = null)
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upgrade_for_existing_issueFile()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.Spanish }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_language_upgrade_for_existing_issueFile_and_quality_is_same()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_language_upgrade_for_existing_issueFile_and_quality_is_worse()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_upgrade_for_existing_issueFile_for_multi_issues()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_language_upgrade_for_existing_issueFile_for_multi_issues_and_quality_is_same()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_language_upgrade_for_existing_issueFile_for_multi_issues_and_quality_is_worse()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 1)),
                                                                                    Languages = new List<Language> { Language.English }
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_existing_issueFile()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_existing_issueFile_for_multi_issues()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_an_upgrade_for_one_existing_issueFile_for_multi_issue()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .TheFirst(1)
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.SDTV, new Revision(version: 1))
                                                                                }))
                                                     .TheNext(1)
                                                     .With(e => e.IssueFileId = 2)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                                                new IssueFile
                                                                                {
                                                                                    Quality = new QualityModel(Quality.Bluray720p, new Revision(version: 1))
                                                                                }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_if_not_a_revision_upgrade_and_prefers_propers()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.PreferAndUpgrade);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 2)),
                                                             Languages = new List<Language> { Language.Spanish }
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_downgrade_and_language_downgrade_and_a_quality_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<IssueFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteIssue>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localIssue.Quality = new QualityModel(Quality.Bluray2160p);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p),
                                                             Languages = new List<Language> { Language.French }
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localIssue.FileIssueInfo = Builder<ParsedIssueInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_downgrade_but_a_language_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<IssueFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteIssue>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p),
                                                             Languages = new List<Language> { Language.English }
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localIssue.FileIssueInfo = Builder<ParsedIssueInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_a_revision_upgrade_and_does_not_prefer_propers()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.HDTV720p, new Revision(version: 2))
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_when_comparing_to_a_lower_quality_proper()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p, new Revision(version: 2))
                                                         }))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_is_a_preferred_word_upgrade()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<IssueFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteIssue>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p)
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localIssue.FileIssueInfo = Builder<ParsedIssueInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_it_has_an_equal_preferred_word_score()
        {
            Mocker.GetMock<IConfigService>()
                  .Setup(s => s.DownloadPropersAndRepacks)
                  .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<IssueFile>()))
                  .Returns(new List<CustomFormat>());

            Mocker.GetMock<ICustomFormatCalculationService>()
                  .Setup(s => s.ParseCustomFormat(It.IsAny<RemoteIssue>(), It.IsAny<long>()))
                  .Returns(new List<CustomFormat>());

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(
                                                         new IssueFile
                                                         {
                                                             Quality = new QualityModel(Quality.Bluray1080p)
                                                         }))
                                                     .Build()
                                                     .ToList();

            _localIssue.FileIssueInfo = Builder<ParsedIssueInfo>.CreateNew().Build();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_issue_file_is_null()
        {
            _localIssue.Issues = Builder<Issue>.CreateListOfSize(2)
                                                     .All()
                                                     .With(e => e.IssueFileId = 1)
                                                     .With(e => e.IssueFile = new LazyLoaded<IssueFile>(null))
                                                     .Build()
                                                     .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_upgrade_to_custom_format_score()
        {
            var issueFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var issueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _newspaper.QualityProfile.Value.FormatItems = issueFileCustomFormats.Select(c => new ProfileFormatItem
            {
                Format = c,
                Score = 10
            })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(issueFile))
                .Returns(issueFileCustomFormats);

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);
            _localIssue.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localIssue.CustomFormatScore = 20;

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                .All()
                .With(e => e.IssueFileId = 1)
                .With(e => e.IssueFile = new LazyLoaded<IssueFile>(issueFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_not_upgrade_to_custom_format_score_but_is_upgrade_to_quality()
        {
            var issueFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var issueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.Bluray720p)
            };

            _newspaper.QualityProfile.Value.FormatItems = issueFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(issueFile))
                .Returns(issueFileCustomFormats);

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);
            _localIssue.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localIssue.CustomFormatScore = 20;

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                .All()
                .With(e => e.IssueFileId = 1)
                .With(e => e.IssueFile = new LazyLoaded<IssueFile>(issueFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_not_upgrade_to_custom_format_score()
        {
            var issueFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var issueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _newspaper.QualityProfile.Value.FormatItems = issueFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(issueFile))
                .Returns(issueFileCustomFormats);

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);
            _localIssue.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localIssue.CustomFormatScore = 20;

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                .All()
                .With(e => e.IssueFileId = 1)
                .With(e => e.IssueFile = new LazyLoaded<IssueFile>(issueFile))
                .Build()
                .ToList();

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_return_false_and_a_specific_reason_if_not_upgrade_to_custom_format_score_after_local_file_rename_but_was_before()
        {
            var issueFileCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();

            var issueFile = new IssueFile
            {
                Quality = new QualityModel(Quality.Bluray1080p)
            };

            _newspaper.QualityProfile.Value.FormatItems = issueFileCustomFormats.Select(c => new ProfileFormatItem
                {
                    Format = c,
                    Score = 50
                })
                .ToList();

            Mocker.GetMock<IConfigService>()
                .Setup(s => s.DownloadPropersAndRepacks)
                .Returns(ProperDownloadTypes.DoNotPrefer);

            Mocker.GetMock<ICustomFormatCalculationService>()
                .Setup(s => s.ParseCustomFormat(issueFile))
                .Returns(issueFileCustomFormats);

            _localIssue.Quality = new QualityModel(Quality.Bluray1080p);
            _localIssue.CustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localIssue.CustomFormatScore = 20;
            _localIssue.OriginalFileNameCustomFormats = Builder<CustomFormat>.CreateListOfSize(1).Build().ToList();
            _localIssue.OriginalFileNameCustomFormatScore = 60;

            _localIssue.Issues = Builder<Issue>.CreateListOfSize(1)
                .All()
                .With(e => e.IssueFileId = 1)
                .With(e => e.IssueFile = new LazyLoaded<IssueFile>(issueFile))
                .Build()
                .ToList();

            var result = Subject.IsSatisfiedBy(_localIssue, null);
            result.Accepted.Should().BeFalse();
            result.Reason.Should().Be(ImportRejectionReason.NotCustomFormatUpgradeAfterRename);
        }
    }
}
