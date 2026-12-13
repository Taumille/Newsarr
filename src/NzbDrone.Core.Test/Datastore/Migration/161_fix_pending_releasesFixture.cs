using System;
using System.Collections.Generic;
using System.Linq;
using Dapper;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Datastore.Migration;
using NzbDrone.Core.Download.Pending;
using NzbDrone.Core.Languages;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Migration
{
    [TestFixture]
    public class fix_pending_releasesFixture : MigrationTest<remove_plex_hometheatre>
    {
        [Test]
        public void should_fix_quality_for_pending_releases()
        {
            SqlMapper.AddTypeHandler(new EmbeddedDocumentConverter<ParsedIssueInfo162>());

            var db = WithDapperMigrationTestDb(c =>
            {
                c.Insert.IntoTable("PendingReleases").Row(new
                {
                    NewspaperId = 1,
                    Title = "Test Newspaper",
                    Added = DateTime.UtcNow,
                    ParsedIssueInfo = @"{
  ""releaseTitle"": ""Nurses.2020.S02E10.720p.HDTV.x264 - SYNCOPY"",
  ""newspaperTitle"": ""Nurses 2020"",
  ""newspaperTitleInfo"": {
    ""title"": ""Nurses 2020"",
    ""titleWithoutYear"": ""Nurses"",
    ""year"": 2020
  },
  ""quality"": {
    ""quality"": {
      ""id"": 4,
      ""name"": ""HDTV-720p"",
      ""source"": ""television"",
      ""resolution"": 720
    },
    ""revision"": {
      ""version"": 1,
      ""real"": 0,
      ""isRepack"": false
    }
  },
  ""seasonNumber"": 2,
  ""issueNumbers"": [
    10
  ],
  ""absoluteIssueNumbers"": [],
  ""specialAbsoluteIssueNumbers"": [],
  ""language"": {
    ""id"": 1,
    ""name"": ""English""
  },
  ""fullSeason"": false,
  ""isPartialSeason"": false,
  ""isMultiSeason"": false,
  ""isSeasonExtra"": false,
  ""special"": false,
  ""releaseGroup"": ""SYNCOPY"",
  ""releaseHash"": """",
  ""seasonPart"": 0,
  ""releaseTokens"": "".720p.HDTV.x264-SYNCOPY"",
  ""isDaily"": false,
  ""isAbsoluteNumbering"": false,
  ""isPossibleSpecialIssue"": false,
  ""isPossibleSceneSeasonSpecial"": false
}",
                    Release = "{}",
                    Reason = (int)PendingReleaseReason.Delay
                });
            });

            var json = db.Query<string>("SELECT \"ParsedIssueInfo\" FROM \"PendingReleases\"").First();

            var pending = db.Query<ParsedIssueInfo162>("SELECT \"ParsedIssueInfo\" FROM \"PendingReleases\"").First();
            pending.Quality.Quality.Should().Be(Quality.HDTV720p.Id);
            pending.Language.Should().Be(Language.English.Id);
        }

        private class NewspaperTitleInfo161
        {
            public string Title { get; set; }
            public string TitleWithoutYear { get; set; }
            public int Year { get; set; }
        }

        private class ParsedIssueInfo162
        {
            public string NewspaperTitle { get; set; }
            public NewspaperTitleInfo161 NewspaperTitleInfo { get; set; }
            public QualityModel162 Quality { get; set; }
            public int SeasonNumber { get; set; }
            public List<int> IssueNumbers { get; set; }
            public List<int> AbsoluteIssueNumbers { get; set; }
            public List<int> SpecialAbsoluteIssueNumbers { get; set; }
            public int Language { get; set; }
            public bool FullSeason { get; set; }
            public bool IsPartialSeason { get; set; }
            public bool IsMultiSeason { get; set; }
            public bool IsSeasonExtra { get; set; }
            public bool Speacial { get; set; }
            public string ReleaseGroup { get; set; }
            public string ReleaseHash { get; set; }
            public int SeasonPart { get; set; }
            public string ReleaseTokens { get; set; }
            public bool IsDaily { get; set; }
            public bool IsAbsoluteNumbering { get; set; }
            public bool IsPossibleSpecialIssue { get; set; }
            public bool IsPossibleSceneSeasonSpecial { get; set; }
        }

        private class QualityModel162
        {
            public int Quality { get; set; }
            public Revision162 Revision { get; set; }
        }

        private class Revision162
        {
            public int Version { get; set; }
            public int Real { get; set; }
            public bool IsRepack { get; set; }
        }
    }
}
