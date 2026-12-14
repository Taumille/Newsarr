using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class IssnFixture
    {
        [TestCase("0261-3077", "0261-3077")]
        [TestCase("02613077", "0261-3077")]
        [TestCase(" 0261 3077 ", "0261-3077")]
        [TestCase("2049-363x", "2049-363X")]
        [TestCase("1234", "1234")]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void should_normalize(string input, string expected)
        {
            Issn.Normalize(input).Should().Be(expected);
        }

        [TestCase("0261-3077", true)]
        [TestCase("2049-3630", true)]
        [TestCase("0000-0019", true)]
        [TestCase("0261-3078", false)]
        [TestCase("not-an-issn", false)]
        [TestCase("", false)]
        public void should_validate(string input, bool expected)
        {
            Issn.IsValid(input).Should().Be(expected);
        }
    }
}
