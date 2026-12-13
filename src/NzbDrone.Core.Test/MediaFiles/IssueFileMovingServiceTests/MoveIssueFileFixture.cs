using System;
using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.Events;
using NzbDrone.Core.Messaging.Events;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueFileMovingServiceTests
{
    [TestFixture]
    public class MoveIssueFileFixture : CoreTest<IssueFileMovingService>
    {
        private Newspaper _newspaper;
        private IssueFile _issueFile;
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\Newspaper".AsOsAgnostic())
                                     .Build();

            _issueFile = Builder<IssueFile>.CreateNew()
                                               .With(f => f.Path = null)
                                               .With(f => f.RelativePath = @"Season 1\File.avi")
                                               .Build();

            _localIssue = Builder<LocalIssue>.CreateNew()
                                                 .With(l => l.Newspaper = _newspaper)
                                                 .With(l => l.Issues = Builder<Issue>.CreateListOfSize(1).Build().ToList())
                                                 .Build();

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildFilePath(It.IsAny<List<Issue>>(), It.IsAny<Newspaper>(), It.IsAny<IssueFile>(), It.IsAny<string>(), It.IsAny<NamingConfig>(), It.IsAny<List<CustomFormat>>()))
                  .Returns(@"C:\Test\TV\Newspaper\Season 01\File Name.avi".AsOsAgnostic());

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.BuildSeasonPath(It.IsAny<Newspaper>(), It.IsAny<int>()))
                  .Returns(@"C:\Test\TV\Newspaper\Season 01".AsOsAgnostic());

            var rootFolder = @"C:\Test\TV\".AsOsAgnostic();

            Mocker.GetMock<IRootFolderService>()
                .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                .Returns(rootFolder);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(rootFolder))
                  .Returns(true);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FileExists(It.IsAny<string>()))
                  .Returns(true);
        }

        [Test]
        public void should_catch_UnauthorizedAccessException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<UnauthorizedAccessException>();

            Subject.MoveIssueFile(_issueFile, _localIssue);
        }

        [Test]
        public void should_catch_InvalidOperationException_during_folder_inheritance()
        {
            WindowsOnly();

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.InheritFolderPermissions(It.IsAny<string>()))
                  .Throws<InvalidOperationException>();

            Subject.MoveIssueFile(_issueFile, _localIssue);
        }

        [Test]
        public void should_notify_on_newspaper_folder_creation()
        {
            Subject.MoveIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<IssueFolderCreatedEvent>(It.Is<IssueFolderCreatedEvent>(p =>
                      p.NewspaperFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_notify_on_season_folder_creation()
        {
            Subject.MoveIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<IssueFolderCreatedEvent>(It.Is<IssueFolderCreatedEvent>(p =>
                      p.SeasonFolder.IsNotNullOrWhiteSpace())),
                      Times.Once());
        }

        [Test]
        public void should_not_notify_if_newspaper_folder_already_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_newspaper.Path))
                  .Returns(true);

            Subject.MoveIssueFile(_issueFile, _localIssue);

            Mocker.GetMock<IEventAggregator>()
                  .Verify(s => s.PublishEvent<IssueFolderCreatedEvent>(It.Is<IssueFolderCreatedEvent>(p =>
                      p.NewspaperFolder.IsNotNullOrWhiteSpace())),
                      Times.Never());
        }
    }
}
