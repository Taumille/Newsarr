using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Download;
using NzbDrone.Core.History;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class AlreadyImportedSpecificationFixture : CoreTest<AlreadyImportedSpecification>
    {
        private Newspaper _newspaper;
        private Issue _issue;
        private LocalIssue _localIssue;
        private DownloadClientItem _downloadClientItem;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.NewspaperType = NewspaperTypes.Standard)
                                     .With(s => s.Path = @"C:\Test\TV\30 Rock".AsOsAgnostic())
                                     .Build();

            _issue = Builder<Issue>.CreateNew()
                .With(e => e.SeasonNumber = 1)
                .With(e => e.AirDateUtc = DateTime.UtcNow)
                .Build();

            _localIssue = new LocalIssue
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Issues = new List<Issue> { _issue },
                                    Newspaper = _newspaper
                                };

            _downloadClientItem = Builder<DownloadClientItem>.CreateNew()
                .Build();
        }

        private void GivenHistory(List<IssueHistory> history)
        {
            Mocker.GetMock<IHistoryService>()
                .Setup(s => s.FindByIssueId(It.IsAny<int>()))
                .Returns(history);
        }

        [Test]
        public void should_accepted_if_download_client_item_is_null()
        {
            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_issue_does_not_have_file()
        {
            _issue.IssueFileId = 0;

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_issue_has_not_been_imported()
        {
            var history = Builder<IssueHistory>.CreateListOfSize(1)
                .All()
                .With(h => h.IssueId = _issue.Id)
                .With(h => h.EventType = IssueHistoryEventType.Grabbed)
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_if_issue_was_grabbed_after_being_imported()
        {
            var history = Builder<IssueHistory>.CreateListOfSize(3)
                .All()
                .With(h => h.IssueId = _issue.Id)
                .TheFirst(1)
                .With(h => h.EventType = IssueHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow)
                .TheNext(1)
                .With(h => h.EventType = IssueHistoryEventType.DownloadFolderImported)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)
                .With(h => h.EventType = IssueHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-2))
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_reject_if_issue_imported_after_being_grabbed()
        {
            var history = Builder<IssueHistory>.CreateListOfSize(2)
                .All()
                .With(h => h.IssueId = _issue.Id)
                .TheFirst(1)
                .With(h => h.EventType = IssueHistoryEventType.DownloadFolderImported)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-1))
                .TheNext(1)
                .With(h => h.EventType = IssueHistoryEventType.Grabbed)
                .With(h => h.Date = DateTime.UtcNow.AddDays(-2))
                .Build()
                .ToList();

            GivenHistory(history);

            Subject.IsSatisfiedBy(_localIssue, _downloadClientItem).Accepted.Should().BeFalse();
        }
    }
}
