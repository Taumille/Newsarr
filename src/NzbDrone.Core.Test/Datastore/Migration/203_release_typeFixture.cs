using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.Extensions;
using NzbDrone.Common.Serializer;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class release_typeFixture : MigrationTest<release_type>
    {
        [Test]
        public void should_convert_single_issue_without_folder()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("IssueFiles").Row(new
                {
                    NewspaperId = 1,
                    SeasonNumber = 1,
                    RelativePath = "Season 01/S01E05.mkv",
                    Size = 125.Megabytes(),
                    DateAdded = DateTime.UtcNow.AddDays(-5),
                    OriginalFilePath = "Newspaper.Title.S01E05.720p.HDTV.x265-Newsarr.mkv",
                    ReleaseGroup = "Newsarr",
                    Quality = new QualityModel(Quality.HDTV720p).ToJson(),
                    Languages = "[1]"
                });
            });

            var items = db.Query<IssueFile203>("SELECT * FROM \"IssueFiles\"");

            items.Should().HaveCount(1);

            items.First().ReleaseType.Should().Be((int)ReleaseType.SingleIssue);
        }

        [Test]
        public void should_convert_single_issue_with_folder()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("IssueFiles").Row(new
                {
                    NewspaperId = 1,
                    SeasonNumber = 1,
                    RelativePath = "Season 01/S01E05.mkv",
                    Size = 125.Megabytes(),
                    DateAdded = DateTime.UtcNow.AddDays(-5),
                    OriginalFilePath = "Newspaper.Title.S01E05.720p.HDTV.x265-Newsarr/S01E05.mkv",
                    ReleaseGroup = "Newsarr",
                    Quality = new QualityModel(Quality.HDTV720p).ToJson(),
                    Languages = "[1]"
                });
            });

            var items = db.Query<IssueFile203>("SELECT * FROM \"IssueFiles\"");

            items.Should().HaveCount(1);

            items.First().ReleaseType.Should().Be((int)ReleaseType.SingleIssue);
        }

        [Test]
        public void should_convert_multi_issue_without_folder()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("IssueFiles").Row(new
                {
                    NewspaperId = 1,
                    SeasonNumber = 1,
                    RelativePath = "Season 01/S01E05.mkv",
                    Size = 125.Megabytes(),
                    DateAdded = DateTime.UtcNow.AddDays(-5),
                    OriginalFilePath = "Newspaper.Title.S01E05E06.720p.HDTV.x265-Newsarr.mkv",
                    ReleaseGroup = "Newsarr",
                    Quality = new QualityModel(Quality.HDTV720p).ToJson(),
                    Languages = "[1]"
                });
            });

            var items = db.Query<IssueFile203>("SELECT * FROM \"IssueFiles\"");

            items.Should().HaveCount(1);

            items.First().ReleaseType.Should().Be((int)ReleaseType.MultiIssue);
        }

        [Test]
        public void should_convert_multi_issue_with_folder()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("IssueFiles").Row(new
                {
                    NewspaperId = 1,
                    SeasonNumber = 1,
                    RelativePath = "Season 01/S01E05.mkv",
                    Size = 125.Megabytes(),
                    DateAdded = DateTime.UtcNow.AddDays(-5),
                    OriginalFilePath = "Newspaper.Title.S01E05E06.720p.HDTV.x265-Newsarr/S01E05E06.mkv",
                    ReleaseGroup = "Newsarr",
                    Quality = new QualityModel(Quality.HDTV720p).ToJson(),
                    Languages = "[1]"
                });
            });

            var items = db.Query<IssueFile203>("SELECT * FROM \"IssueFiles\"");

            items.Should().HaveCount(1);

            items.First().ReleaseType.Should().Be((int)ReleaseType.MultiIssue);
        }

        [Test]
        public void should_convert_season_pack_with_folder()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("IssueFiles").Row(new
                {
                    NewspaperId = 1,
                    SeasonNumber = 1,
                    RelativePath = "Season 01/S01E05.mkv",
                    Size = 125.Megabytes(),
                    DateAdded = DateTime.UtcNow.AddDays(-5),
                    OriginalFilePath = "Newspaper.Title.S01.720p.HDTV.x265-Newsarr/S01E05.mkv",
                    ReleaseGroup = "Newsarr",
                    Quality = new QualityModel(Quality.HDTV720p).ToJson(),
                    Languages = "[1]"
                });
            });

            var items = db.Query<IssueFile203>("SELECT * FROM \"IssueFiles\"");

            items.Should().HaveCount(1);

            items.First().ReleaseType.Should().Be((int)ReleaseType.SeasonPack);
        }

        [Test]
        public void should_not_convert_issue_without_original_file_path()
        {
            var db = WithMigrationTestDb(c =>
            {
                c.Insert.IntoTable("IssueFiles").Row(new
                {
                    NewspaperId = 1,
                    SeasonNumber = 1,
                    RelativePath = "Season 01/S01E05.mkv",
                    Size = 125.Megabytes(),
                    DateAdded = DateTime.UtcNow.AddDays(-5),
                    ReleaseGroup = "Newsarr",
                    Quality = new QualityModel(Quality.HDTV720p).ToJson(),
                    Languages = "[1]"
                });
            });

            var items = db.Query<IssueFile203>("SELECT * FROM \"IssueFiles\"");

            items.Should().HaveCount(1);

            items.First().ReleaseType.Should().Be((int)ReleaseType.Unknown);
        }

        public class IssueFile203
        {
            public int Id { get; set; }
            public int NewspaperId { get; set; }
            public int SeasonNumber { get; set; }
            public string RelativePath { get; set; }
            public long Size { get; set; }
            public DateTime DateAdded { get; set; }
            public string OriginalFilePath { get; set; }
            public string SceneName { get; set; }
            public string ReleaseGroup { get; set; }
            public QualityModel Quality { get; set; }
            public long IndexerFlags { get; set; }
            public MediaInfoModel MediaInfo { get; set; }
            public List<int> Languages { get; set; }
            public long ReleaseType { get; set; }
        }
    }
}
