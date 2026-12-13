using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.DataAugmentation.Scene;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.ParserTests.ParsingServiceTests
{
    [TestFixture]
    public class GetNewspaperFixture : CoreTest<ParsingService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>()))
                  .Returns(new List<Newspaper>());

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.FindAllByTitle(It.IsAny<string>(), It.IsAny<int>()))
                  .Returns(new List<Newspaper>());
        }

        [Test]
        public void should_use_passed_in_title_when_it_cannot_be_parsed()
        {
            const string title = "30 Stone";

            Subject.GetNewspaper(title);

            Mocker.GetMock<INewspaperService>()
                  .Verify(s => s.FindAllByTitle(title), Times.Once());
        }

        [Test]
        public void should_use_parsed_newspaper_title()
        {
            const string title = "30.Stone.S01E01.720p.hdtv";

            Subject.GetNewspaper(title);

            Mocker.GetMock<INewspaperService>()
                  .Verify(s => s.FindAllByTitle(Parser.Parser.ParseTitle(title).NewspaperTitle), Times.Once());
        }

        [Test]
        public void should_fallback_to_title_without_year_and_year_when_title_lookup_fails()
        {
            const string title = "Show.2004.S01E01.720p.hdtv";
            var parsedIssueInfo = Parser.Parser.ParseTitle(title);

            Subject.GetNewspaper(title);

            Mocker.GetMock<INewspaperService>()
                  .Verify(s => s.FindAllByTitle(parsedIssueInfo.NewspaperTitleInfo.TitleWithoutYear,
                                             parsedIssueInfo.NewspaperTitleInfo.Year),
                      Times.Once());
        }

        [Test]
        public void should_report_ambiguous_newspaper_when_title_matches_multiple_newspaper()
        {
            var newspaper = new Newspaper { Id = 1, Title = "30 Stone", TvdbId = 100 };
            var otherNewspaper = new Newspaper { Id = 2, Title = "30 Stone", TvdbId = 200 };

            Mocker.GetMock<INewspaperService>().Setup(v => v.FindAllByTitle("30 Stone")).Returns(new List<Newspaper> { newspaper, otherNewspaper });

            var result = Subject.GetNewspaperMatch("30.Stone.S01E01.720p.hdtv");

            result.Newspaper.Should().BeNull();
            result.AmbiguousNewspaper.Should().BeEquivalentTo(new[] { newspaper, otherNewspaper });
        }

        [Test]
        public void should_parse_concatenated_title()
        {
            var newspaper = new Newspaper { TvdbId = 100 };
            Mocker.GetMock<INewspaperService>().Setup(v => v.FindAllByTitle("Welcome")).Returns(new List<Newspaper> { newspaper });
            Mocker.GetMock<ISceneMappingService>().Setup(v => v.FindTvdbId("Mairimashita", It.IsAny<string>(), It.IsAny<int>())).Returns(100);

            var result = Subject.GetNewspaper("Welcome (Mairimashita).S01E01.720p.WEB-DL-Viva");

            result.Should().NotBeNull();
            result.TvdbId.Should().Be(100);
        }

        [Test]
        public void should_report_alias_match_type_when_matched_by_scene_mapping()
        {
            var newspaper = new Newspaper { Id = 1, TvdbId = 100 };

            Mocker.GetMock<ISceneMappingService>().Setup(v => v.FindTvdbId("30 Stone", It.IsAny<string>(), It.IsAny<int>())).Returns(100);
            Mocker.GetMock<INewspaperService>().Setup(v => v.FindByTvdbId(100)).Returns(newspaper);

            var result = Subject.GetNewspaperMatch("30.Stone.S01E01.720p.hdtv");

            result.Newspaper.Should().Be(newspaper);
            result.MatchType.Should().Be(NewspaperMatchType.Alias);
        }

        [Test]
        public void should_report_title_match_type_when_matched_by_title()
        {
            var newspaper = new Newspaper { Id = 1, TvdbId = 100 };

            Mocker.GetMock<INewspaperService>().Setup(v => v.FindAllByTitle("30 Stone")).Returns(new List<Newspaper> { newspaper });

            var result = Subject.GetNewspaperMatch("30.Stone.S01E01.720p.hdtv");

            result.Newspaper.Should().Be(newspaper);
            result.MatchType.Should().Be(NewspaperMatchType.Title);
        }
    }
}
