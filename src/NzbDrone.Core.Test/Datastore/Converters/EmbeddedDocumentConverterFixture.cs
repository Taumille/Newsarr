using System.Data;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class EmbeddedDocumentConverterFixture : CoreTest
    {
        private static string Serialize(ParsedIssueInfo parsedIssueInfo)
        {
            var converter = new EmbeddedDocumentConverter<ParsedIssueInfo>();
            var parameter = new Mock<IDbDataParameter>();
            parameter.SetupProperty(p => p.Value);

            converter.SetValue(parameter.Object, parsedIssueInfo);

            return (string)parameter.Object.Value;
        }

        private static ParsedIssueInfo Deserialize(string json)
        {
            return new EmbeddedDocumentConverter<ParsedIssueInfo>().Parse(json);
        }

        [Test]
        public void should_round_trip_season_numbers_for_a_multi_season_pack()
        {
            var parsedIssueInfo = new ParsedIssueInfo
            {
                NewspaperTitle = "Newspaper Title",
                SeasonNumbers = [1, 2, 3],
                FullSeason = true
            };

            var json = Serialize(parsedIssueInfo);
            var result = Deserialize(json);

            json.Should().NotContain("\"seasonNumber\"");

            result.SeasonNumbers.Should().Equal(1, 2, 3);
            result.IsMultiSeason.Should().BeTrue();
        }
    }
}
