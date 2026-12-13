using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.MediaFiles.IssueImport.Aggregation.Aggregators;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Aggregation.Aggregators
{
    [TestFixture]
    public class AugmentIssuesFixture : CoreTest<AggregateIssues>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew().Build();

            var augmenters = new List<Mock<IAggregateLocalIssue>>
                             {
                                 new Mock<IAggregateLocalIssue>()
                             };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetIssues(It.IsAny<ParsedIssueInfo>(), _newspaper, It.IsAny<bool>(), null))
                  .Returns(Builder<Issue>.CreateListOfSize(1).BuildList());

            Mocker.SetConstant(augmenters.Select(c => c.Object));
        }

        [Test]
        public void should_not_use_folder_for_full_season()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01");
            var localIssue = new LocalIssue
                               {
                                   FileIssueInfo = fileIssueInfo,
                                   FolderIssueInfo = folderIssueInfo,
                                   Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.mkv".AsOsAgnostic(),
                                   Newspaper = _newspaper
                               };

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(fileIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_file_for_multi_season_folder_and_download_client_item()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S02E03");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01-S03");
            var localIssue = new LocalIssue
                               {
                                   FileIssueInfo = fileIssueInfo,
                                   FolderIssueInfo = folderIssueInfo,
                                   DownloadClientIssueInfo = folderIssueInfo,
                                   Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01-S03\Newspaper.Title.S02E03.mkv".AsOsAgnostic(),
                                   Newspaper = _newspaper
                               };

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(fileIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_when_it_contains_more_than_one_valid_video_file()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01\Newspaper.Title.S01E01.mkv".AsOsAgnostic(),
                Newspaper = _newspaper,
                OtherVideoFiles = true
            };

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(fileIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_not_use_folder_name_if_file_name_is_scene_name()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01E01\Newspaper.Title.S01E01.720p.HDTV-Newsarr.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(fileIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_folder_when_only_one_video_file()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var localIssue = new LocalIssue
            {
                FileIssueInfo = fileIssueInfo,
                FolderIssueInfo = folderIssueInfo,
                Path = @"C:\Test\Unsorted TV\Newspaper.Title.S01E01\Newspaper.Title.S01E01.mkv".AsOsAgnostic(),
                Newspaper = _newspaper
            };

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(folderIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_file_when_folder_is_absolute_and_file_is_not()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.S01E01");
            var folderIssueInfo = Parser.Parser.ParseTitle("Newspaper.Title.01");
            var localIssue = new LocalIssue
                               {
                                   FileIssueInfo = fileIssueInfo,
                                   FolderIssueInfo = folderIssueInfo,
                                   Path = @"C:\Test\Unsorted TV\Newspaper.Title.101\Newspaper.Title.S01E01.mkv".AsOsAgnostic(),
                                   Newspaper = _newspaper
                               };

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(fileIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }

        [Test]
        public void should_use_special_info_when_not_null()
        {
            var fileIssueInfo = Parser.Parser.ParseTitle("S00E01");
            var specialIssueInfo = fileIssueInfo.JsonClone();

            var localIssue = new LocalIssue
                               {
                                   FileIssueInfo = fileIssueInfo,
                                   Path = @"C:\Test\TV\Newspaper\Specials\S00E01.mkv".AsOsAgnostic(),
                                   Newspaper = _newspaper
                               };

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.GetIssues(fileIssueInfo, _newspaper, It.IsAny<bool>(), null))
                  .Returns(new List<Issue>());

            Mocker.GetMock<IParsingService>()
                  .Setup(s => s.ParseSpecialIssueTitle(fileIssueInfo, It.IsAny<string>(), _newspaper))
                  .Returns(specialIssueInfo);

            Subject.Aggregate(localIssue, null);

            Mocker.GetMock<IParsingService>()
                  .Verify(v => v.GetIssues(specialIssueInfo, _newspaper, localIssue.SceneSource, null), Times.Once());
        }
    }
}
