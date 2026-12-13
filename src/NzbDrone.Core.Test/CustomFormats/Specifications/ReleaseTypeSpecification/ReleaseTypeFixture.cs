using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.CustomFormats.Specifications.ReleaseTypeSpecification
{
    [TestFixture]
    public class ReleaseTypeFixture : CoreTest<Core.CustomFormats.ReleaseTypeSpecification>
    {
        [Test]
        public void should_be_valid_for_multi_season_pack()
        {
            Subject.Value = (int)ReleaseType.MultiSeasonPack;

            Subject.Validate().IsValid.Should().BeTrue();
        }
    }
}
