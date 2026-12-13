using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.OrganizerTests
{
    [TestFixture]
    public class FileNameValidationServiceFixture : CoreTest<FileNameValidationService>
    {
        private List<Issue> GivenIssues(params string[] airDates)
        {
            return airDates.Select((a, i) => new Issue { IssueNumber = i + 1, AirDate = a }).ToList();
        }

        private SampleResult GivenSample(string fileName, List<Issue> issues)
        {
            return new SampleResult { FileName = fileName, Issues = issues };
        }

        [Test]
        public void should_accept_date_based_standard_filename()
        {
            var result = GivenSample("The Newspaper Title's! - 2013 10 30 - Issue Title",
                GivenIssues("2013-10-30"));

            Subject.ValidateStandardFilename(result).Should().BeNull();
        }

        [Test]
        public void should_accept_date_based_multi_issue_standard_filename()
        {
            var result = GivenSample("The Newspaper Title's! - 2013 10 30 - Issue Title",
                GivenIssues("2013-10-30", null, null));

            Subject.ValidateStandardFilename(result).Should().BeNull();
        }

        [Test]
        public void should_reject_when_date_does_not_match()
        {
            var result = GivenSample("The Newspaper Title's! - 2013 10 30 - Issue Title",
                GivenIssues("2013-10-31"));

            Subject.ValidateStandardFilename(result).Should().NotBeNull();
        }

        [Test]
        public void should_accept_date_based_anime_filename()
        {
            var result = GivenSample("The Newspaper Title's! - 2013 10 30 - Issue Title",
                GivenIssues("2013-10-30"));

            Subject.ValidateAnimeFilename(result).Should().BeNull();
        }
    }
}
