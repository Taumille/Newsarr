using System.Linq;
using System.Threading;
using FluentAssertions;
using Newsarr.Api.V3.Newspaper;
using NUnit.Framework;
using NzbDrone.Test.Common;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class IssueFixture : IntegrationTest
    {
        private NewspaperResource _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = GivenNewspaperWithIssues();
        }

        private NewspaperResource GivenNewspaperWithIssues()
        {
            var newNewspaper = Newspaper.Lookup("archer").Single(c => c.TvdbId == 110381);

            newNewspaper.QualityProfileId = 1;
            newNewspaper.Path = @"C:\Test\Archer".AsOsAgnostic();

            newNewspaper = Newspaper.Post(newNewspaper);

            WaitForCompletion(() => Issues.GetIssuesInNewspaper(newNewspaper.Id).Count > 0);

            return newNewspaper;
        }

        [Test]
        public void should_be_able_to_get_all_issues_in_newspaper()
        {
            Issues.GetIssuesInNewspaper(_newspaper.Id).Count.Should().BeGreaterThan(0);
        }

        [Test]
        public void should_be_able_to_get_a_single_issue()
        {
            var issues = Issues.GetIssuesInNewspaper(_newspaper.Id);

            Issues.Get(issues.First().Id).Should().NotBeNull();
        }

        [Test]
        public void should_be_able_to_set_monitor_status()
        {
            var issues = Issues.GetIssuesInNewspaper(_newspaper.Id);
            var updatedIssue = issues.First();
            updatedIssue.Monitored = false;

            Issues.SetMonitored(updatedIssue).Monitored.Should().BeFalse();
        }

        [TearDown]
        public void TearDown()
        {
            Newspaper.Delete(_newspaper.Id);
            Thread.Sleep(2000);
        }
    }
}
