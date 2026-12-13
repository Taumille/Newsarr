using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Extras.Others;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Others
{
    [TestFixture]
    public class OtherExtraServiceFixture : CoreTest<OtherExtraService>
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
                                               .With(f => f.RelativePath = @"Season 1\Newspaper Title - 2024-10-11.mkv")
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
        }

        [Test]
        [TestCase("Newspaper Title - 2024-10-11.nfo", "Newspaper Title - 2024-10-11.nfo")]
        [TestCase("Newspaper.Title.2024-10-11.nfo", "Newspaper Title - 2024-10-11.nfo")]
        [TestCase("Newspaper-Title-2024-10-11.nfo", "Newspaper Title - 2024-10-11.nfo")]
        [TestCase("Newspaper Title 2024-10-11.nfo", "Newspaper Title - 2024-10-11.nfo")]
        [TestCase("Newspaper_Title_2024-10-11.nfo", "Newspaper Title - 2024-10-11.nfo")]
        [TestCase("2024-10-11.thumb.jpg", "Newspaper Title - 2024-10-11.jpg")]
        [TestCase(@"Newspaper.Title.2024-10-11\thumb.jpg", "Newspaper Title - 2024-10-11.jpg")]
        public void should_import_matching_file(string filePath, string expectedOutputPath)
        {
            var files = new List<string> { Path.Combine(_issueFolder, filePath).AsOsAgnostic() };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(1);

            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", expectedOutputPath).AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_not_import_multiple_nfo_files()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.nfo").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper_Title_2024-10-11.nfo").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(1);
        }

        [Test]
        [TestCase(@"audio_folder_1\Newspaper Title 2024-10-11.mka", @"audio_folder_2\Newspaper Title 2024-10-11.mka", "Newspaper Title - 2024-10-11.1.mka", "Newspaper Title - 2024-10-11.2.mka")]
        public void should_import_all_files_with_same_name(string firstExtraFilePath, string secondExtraFilePath, string firstOutputPath, string secondOutputPath)
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, firstExtraFilePath).AsOsAgnostic(),
                Path.Combine(_issueFolder, secondExtraFilePath).AsOsAgnostic()
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(2);

            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", firstOutputPath).AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", secondOutputPath).AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_increment_suffix_for_each_duplicate_file()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, @"audio_folder_1\Newspaper Title 2024-10-11.mka").AsOsAgnostic(),
                Path.Combine(_issueFolder, @"audio_folder_2\Newspaper Title 2024-10-11.mka").AsOsAgnostic(),
                Path.Combine(_issueFolder, @"audio_folder_3\Newspaper Title 2024-10-11.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(3);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.1.mka").AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.2.mka").AsOsAgnostic()).Should().Be(true);
            results[2].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.3.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_suffix_files_matched_by_filename_prefix()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.behind_scenes.mka").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.commentary.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(2);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.1.mka").AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.2.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_suffix_files_matched_by_both_filename_and_issue_info()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.behind_scenes.mka").AsOsAgnostic(),
                Path.Combine(_issueFolder, @"extras\2024-10-11.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(2);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.1.mka").AsOsAgnostic()).Should().Be(true);
            results[1].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.2.mka").AsOsAgnostic()).Should().Be(true);
        }

        [Test]
        public void should_not_suffix_when_other_files_do_not_match_issue()
        {
            var files = new List<string>
            {
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-11.mka").AsOsAgnostic(),
                Path.Combine(_issueFolder, "Newspaper.Title.2024-10-12.mka").AsOsAgnostic(),
            };

            var results = Subject.ImportFiles(_localIssue, _issueFile, files, true).ToList();

            results.Count.Should().Be(1);
            results[0].RelativePath.AsOsAgnostic().PathEquals(Path.Combine("Season 1", "Newspaper Title - 2024-10-11.mka").AsOsAgnostic()).Should().Be(true);
        }
    }
}
