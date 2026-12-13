using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Subtitles;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.MediaFiles.IssueImport;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Subtitles
{
    [TestFixture]
    public class SubtitleServiceFixture : CoreTest<SubtitleService>
    {
        private Newspaper _newspaper;
        private IssueFile _issueFile;
        private LocalIssue _localIssue;

        private string _newspaperFolder;
        private string _issueFolder;

        [SetUp]
        public void Setup()
        {
            _newspaperFolder = @"C:\Test\TV\Newspaper Title".AsOsAgnostic();
            _issueFolder = @"C:\Test\Unsorted TV\Newspaper".AsOsAgnostic();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = _newspaperFolder)
                                     .With(s => s.NewspaperType = NewspaperTypes.Daily)
                                     .Build();

            var issues = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .Build()
                                           .ToList();

            _issueFile = Builder<IssueFile>.CreateNew()
                                               .With(f => f.Path = Path.Combine(_newspaper.Path, "Season 1", "Newspaper Title - 2024-10-11.mkv").AsOsAgnostic())
                                               .With(f => f.RelativePath = @"Season 1\Newspaper Title - 2024-10-11.mkv".AsOsAgnostic())
                                               .Build();

            _localIssue = Builder<LocalIssue>.CreateNew()
                                                 .With(l => l.Newspaper = _newspaper)
                                                 .With(l => l.Issues = issues)
                                                 .With(l => l.Path = Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.mkv").AsOsAgnostic())
                                                 .With(l => l.FileIssueInfo = new ParsedIssueInfo
                                                 {
                                                     AirDate = "2024-10-11"
                                                 })
                                                 .Build();

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetParentFolder(It.IsAny<string>()))
                  .Returns((string path) => Directory.GetParent(path).FullName);

            Mocker.GetMock<IDetectSample>().Setup(s => s.IsSample(It.IsAny<Newspaper>(), It.IsAny<string>(), It.IsAny<bool>()))
                  .Returns(DetectSampleResult.NotSample);
        }

        [Test]
        [TestCase("Newspaper.Title.2024-10-11.en.nfo")]
        public void should_not_import_non_subtitle_file(string filePath)
        {
            var files = new List<string> { Path.Combine(_issueFolder, filePath).AsOsAgnostic() };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(0);
        }

        [Test]
        [TestCase("Newspaper Title - 2024-10-11.srt", "Newspaper Title - 2024-10-11.srt")]
        [TestCase("Newspaper.Title.2024-10-11.en.srt", "Newspaper Title - 2024-10-11.en.srt")]
        [TestCase("Newspaper.Title.2024-10-11.english.srt", "Newspaper Title - 2024-10-11.en.srt")]
        [TestCase("Newspaper-Title-2024-10-11-fr-cc.srt", "Newspaper Title - 2024-10-11.fr.cc.srt")]
        [TestCase("Newspaper Title 2024-10-11_en_sdh_forced.srt", "Newspaper Title - 2024-10-11.en.sdh.forced.srt")]
        [TestCase("Newspaper_Title_2024-10-11 en.srt", "Newspaper Title - 2024-10-11.en.srt")]
        [TestCase(@"Subs\2024-10-11.en.srt", "Newspaper Title - 2024-10-11.en.srt")]
        [TestCase(@"Subs\Newspaper.Title.2024-10-11\2_en.srt", "Newspaper Title - 2024-10-11.en.srt")]
        public void should_import_matching_subtitle_file(string filePath, string expectedOutputPath)
        {
            var files = new List<string> { Path.Combine(_issueFolder, filePath).AsOsAgnostic() };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(1);

            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", expectedOutputPath).AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_import_multiple_subtitle_files_per_language()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.en.srt").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.eng.srt").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Subs", "Newspaper_Title_2024-10-11_en_forced.srt").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Subs", "Newspaper.Title.2024-10-11", "2_fr.srt").AsOsAgnostic()
            };

            var expectedOutputs = new string[]
            {
                "Newspaper Title - 2024-10-11.1.en.srt",
                "Newspaper Title - 2024-10-11.2.en.srt",
                "Newspaper Title - 2024-10-11.en.forced.srt",
                "Newspaper Title - 2024-10-11.fr.srt",
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(expectedOutputs.Length);

            for (var i = 0; i < expectedOutputs.Length; i++)
            {
                results[i].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", expectedOutputs[i]).AsOsAgnostic()).Should().Be(true);
            }
        }

        [Test]
        public void should_import_multiple_subtitle_files_per_language_with_tags()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.en.forced.cc.srt").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.other.en.forced.cc.srt").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.en.forced.sdh.srt").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.en.forced.default.srt").AsOsAgnostic(),
            };

            var expectedOutputs = new[]
            {
                "Newspaper Title - 2024-10-11.1.en.forced.cc.srt",
                "Newspaper Title - 2024-10-11.2.en.forced.cc.srt",
                "Newspaper Title - 2024-10-11.en.forced.sdh.srt",
                "Newspaper Title - 2024-10-11.en.forced.default.srt"
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(expectedOutputs.Length);

            for (var i = 0; i < expectedOutputs.Length; i++)
            {
                results[i].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", expectedOutputs[i]).AsOsAgnostic()).Should().Be(true);
            }
        }

        [Test]
        [TestCase("sub.srt", "Newspaper Title - 2024-10-11.srt")]
        [TestCase(@"Subs\2_en.srt", "Newspaper Title - 2024-10-11.en.srt")]
        public void should_import_unmatching_subtitle_file_if_only_issue(string filePath, string expectedOutputPath)
        {
            var subtitleFile = Path.Combine(_issueFolder, filePath).AsOsAgnostic();

            var sampleFile = Path.Combine(_newspaper.Path, "Season 1", "Newspaper Title - 2024-10-11.sample.mkv").AsOsAgnostic();

            var videoFiles = new string[]
            {
                _localIssue.Path,
                sampleFile
            };

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(It.IsAny<string>(), true))
                  .Returns(videoFiles);

            Mocker.GetMock<IDetectSample>().Setup(s => s.IsSample(It.IsAny<Newspaper>(), sampleFile, It.IsAny<bool>()))
                  .Returns(DetectSampleResult.Sample);

            var results = Subject.ImportFiles(_localIssue, _issueFile, new List<string> { subtitleFile }, true).ToList();

            results.Count.Should().Be(1);

            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", expectedOutputPath).AsOsAgnostic()).Should().Be(true);

            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        [TestCase("sub.srt")]
        [TestCase(@"Subs\2_en.srt")]
        public void should_not_import_unmatching_subtitle_file_if_multiple_issues(string filePath)
        {
            var subtitleFile = Path.Combine(_issueFolder, filePath).AsOsAgnostic();

            var videoFiles = new string[]
            {
                _localIssue.Path,
                Path.Combine(_newspaper.Path, "Season 1", "Newspaper Title - 2024-10-11.sample.mkv").AsOsAgnostic()
            };

            Mocker.GetMock<IDiskProvider>().Setup(s => s.GetFiles(It.IsAny<string>(), true))
                  .Returns(videoFiles);

            var results = Subject.ImportFiles(_localIssue, _issueFile, new List<string> { subtitleFile }, true).ToList();

            results.Count.Should().Be(0);
        }
    }
}
