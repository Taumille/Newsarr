using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.Languages;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation;
using NzbDrone.Core.MediaFiles.IssueImport.Manual;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Manual
{
    [TestFixture]
    public class ManualImportServiceFixture : CoreTest<ManualImportService>
    {
        private Newspaper _newspaper;
        private string _path;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                .With(s => s.Path = @"C:\TV\Newspaper Title".AsOsAgnostic())
                .With(s => s.OriginalLanguage = Language.English)
                .Build();

            _path = @"C:\Downloads\Newspaper.Title.S01-S03\Newspaper.Title.E05.mkv".AsOsAgnostic();

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(_newspaper.Id))
                  .Returns(_newspaper);

            Mocker.GetMock<IIssueService>()
                  .Setup(s => s.GetIssues(It.IsAny<IEnumerable<int>>()))
                  .Returns(new List<Issue> { new Issue { Id = 1, SeasonNumber = 2, IssueNumber = 5 } });

            Mocker.GetMock<IAggregationService>()
                  .Setup(s => s.Augment(It.IsAny<LocalIssue>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalIssue, DownloadClientItem>((l, d) => l);
        }

        private void GivenRejections(params ImportRejection[] rejections)
        {
            Mocker.GetMock<IMakeImportDecision>()
                  .Setup(s => s.GetDecision(It.IsAny<LocalIssue>(), It.IsAny<DownloadClientItem>()))
                  .Returns<LocalIssue, DownloadClientItem>((l, d) => new ImportDecision(l, rejections));
        }

        private ManualImportItem Reprocess()
        {
            return Subject.ReprocessItem(_path, null, _newspaper.Id, 2, new List<int> { 1 }, null, new QualityModel(), null, 0, ReleaseType.MultiSeasonPack);
        }

        [Test]
        public void should_drop_multi_season_rejection_when_issues_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.MultiSeason, "Unable to determine season"));

            Reprocess().Rejections.Should().BeEmpty();
        }

        [Test]
        public void should_keep_other_rejections_when_issues_were_picked()
        {
            GivenRejections(new ImportRejection(ImportRejectionReason.MultiSeason, "Unable to determine season"),
                            new ImportRejection(ImportRejectionReason.Sample, "Sample"));

            Reprocess().Rejections.Select(r => r.Reason).Should().Equal(ImportRejectionReason.Sample);
        }
    }
}
