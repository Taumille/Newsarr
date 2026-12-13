using System.Collections.Generic;
using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport
{
    [TestFixture]
    public class GetSceneNameFixture : CoreTest
    {
        private LocalIssue _localIssue;
        private string _seasonName = "newspaper.title.s02.dvdrip.x264-ingot";
        private string _issueName = "newspaper.title.s02e23.dvdrip.x264-ingot";

        [SetUp]
        public void Setup()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(e => e.QualityProfile = new QualityProfile { Items = Qualities.QualityFixture.GetDefaultQualities() })
                                        .With(s => s.Path = @"C:\Test\TV\Newspaper Title".AsOsAgnostic())
                                        .Build();

            var issue = Builder<Issue>.CreateNew()
                                          .Build();

            _localIssue = new LocalIssue
                            {
                                Newspaper = newspaper,
                                Issues = new List<Issue> { issue },
                                Path = Path.Combine(newspaper.Path, "Newspaper Title - S02E23 - Issue Title.mkv"),
                                Quality = new QualityModel(Quality.Bluray720p),
                                ReleaseGroup = "DRONE"
                            };
        }

        private void GivenExistingFileOnDisk()
        {
            Mocker.GetMock<IMediaFileService>()
                  .Setup(s => s.GetFilesWithRelativePath(It.IsAny<int>(), It.IsAny<string>()))
                  .Returns(new List<IssueFile>());
        }

        [Test]
        public void should_use_download_client_item_title_as_scene_name()
        {
            _localIssue.DownloadClientIssueInfo = new ParsedIssueInfo
                                                      {
                                                          ReleaseTitle = _issueName
                                                      };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .Be(_issueName);
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_full_season()
        {
            _localIssue.DownloadClientIssueInfo = new ParsedIssueInfo
                                                      {
                                                          ReleaseTitle = _seasonName,
                                                          FullSeason = true
                                                      };

            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _seasonName, _issueName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_download_client_item_title_as_scene_name_if_there_are_other_video_files()
        {
            _localIssue.OtherVideoFiles = true;
            _localIssue.DownloadClientIssueInfo = new ParsedIssueInfo
                                                      {
                                                          ReleaseTitle = _seasonName,
                                                          FullSeason = false
                                                      };

            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _seasonName, _issueName)
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_file_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _seasonName, _issueName + ".mkv")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .Be(_issueName);
        }

        [Test]
        public void should_not_use_file_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _issueName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [Test]
        public void should_use_folder_name_as_scenename_only_if_it_looks_like_scenename()
        {
            _localIssue.FolderIssueInfo = new ParsedIssueInfo
                                              {
                                                  ReleaseTitle = _issueName
                                              };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .Be(_issueName);
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_doesnt_look_like_scenename()
        {
            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _issueName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localIssue.FolderIssueInfo = new ParsedIssueInfo
                                              {
                                                  ReleaseTitle = "aaaaa"
                                              };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_is_for_a_full_season()
        {
            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _issueName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localIssue.FolderIssueInfo = new ParsedIssueInfo
                                              {
                                                  ReleaseTitle = _seasonName,
                                                  FullSeason = true
                                              };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_it_is_for_batch()
        {
            var batchName = "[HorribleSubs] Newspaper Title (01-62) [1080p] (Batch)";

            _localIssue.DownloadClientIssueInfo = new ParsedIssueInfo
                                                      {
                                                          FullSeason = false,
                                                          ReleaseTitle = batchName
                                                      };

            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", batchName, "[HorribleSubs] Newspaper Title - 14 [1080p].mkv")
                                     .AsOsAgnostic();

            _localIssue.OtherVideoFiles = true;

            _localIssue.FolderIssueInfo = new ParsedIssueInfo
                                              {
                                                  ReleaseTitle = _seasonName,
                                                  FullSeason = false
                                              };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [Test]
        public void should_not_use_folder_name_as_scenename_if_there_are_other_video_files()
        {
            _localIssue.OtherVideoFiles = true;
            _localIssue.Path = Path.Combine(@"C:\Test\Unsorted TV", _issueName, "aaaaa.mkv")
                                     .AsOsAgnostic();

            _localIssue.FolderIssueInfo = new ParsedIssueInfo
                                              {
                                                  ReleaseTitle = _seasonName,
                                                  FullSeason = false
                                              };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .BeNull();
        }

        [TestCase(".mkv")]
        [TestCase(".par2")]
        [TestCase(".nzb")]
        public void should_remove_extension_from_nzb_title_for_scene_name(string extension)
        {
            _localIssue.DownloadClientIssueInfo = new ParsedIssueInfo
                                                      {
                                                          ReleaseTitle = _issueName + extension
                                                      };

            SceneNameCalculator.GetSceneName(_localIssue).Should()
                               .Be(_issueName);
        }
    }
}
