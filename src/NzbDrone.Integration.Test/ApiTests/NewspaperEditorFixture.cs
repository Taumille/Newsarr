using System.Linq;
using FluentAssertions;
using Newsarr.Api.V3.Newspaper;
using NUnit.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class NewspaperEditorFixture : IntegrationTest
    {
        private void GivenExistingNewspaper()
        {
            WaitForCompletion(() => QualityProfiles.All().Count > 0);

            foreach (var title in new[] { "90210", "Dexter" })
            {
                var newNewspaper = Newspaper.Lookup(title).First();

                newNewspaper.QualityProfileId = 1;
                newNewspaper.Path = string.Format(@"C:\Test\{0}", title).AsOsAgnostic();

                Newspaper.Post(newNewspaper);
            }
        }

        [Test]
        public void should_be_able_to_update_multiple_newspaper()
        {
            GivenExistingNewspaper();

            var newspaper = Newspaper.All();

            var newspaperEditor = new NewspaperEditorResource
            {
                QualityProfileId = 2,
                NewspaperIds = newspaper.Select(s => s.Id).ToList()
            };

            var result = Newspaper.Editor(newspaperEditor);

            result.Should().HaveCount(2);
            result.TrueForAll(s => s.QualityProfileId == 2).Should().BeTrue();
        }
    }
}
