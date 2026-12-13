using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.ParserTests
{
    [TestFixture]
    public class ValidateParsedIssueInfoFixture : CoreTest
    {
        private ParsedIssueInfo _parsedIssueInfo;
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _parsedIssueInfo = Builder<ParsedIssueInfo>.CreateNew()
                                                           .With(p => p.AirDate = null)
                                                           .Build();

            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.NewspaperType = NewspaperTypes.Standard)
                                     .Build();
        }

        private void GivenDailyParsedIssueInfo()
        {
            _parsedIssueInfo.AirDate = "2018-05-21";
        }

        private void GivenDailyNewspaper()
        {
            _newspaper.NewspaperType = NewspaperTypes.Daily;
        }

        [Test]
        public void should_return_true_if_issue_info_is_not_daily()
        {
            ValidateParsedIssueInfo.ValidateForNewspaperType(_parsedIssueInfo, _newspaper).Should().BeTrue();
        }

        [Test]
        public void should_return_true_if_issue_info_is_daily_for_daily_newspaper()
        {
            GivenDailyParsedIssueInfo();
            GivenDailyNewspaper();

            ValidateParsedIssueInfo.ValidateForNewspaperType(_parsedIssueInfo, _newspaper).Should().BeTrue();
        }

        [Test]
        public void should_return_false_if_issue_info_is_daily_for_standard_newspaper()
        {
            GivenDailyParsedIssueInfo();

            ValidateParsedIssueInfo.ValidateForNewspaperType(_parsedIssueInfo, _newspaper).Should().BeFalse();
            ExceptionVerification.ExpectedWarns(1);
        }

        [Test]
        public void should_not_log_warning_if_warnIfInvalid_is_false()
        {
            GivenDailyParsedIssueInfo();

            ValidateParsedIssueInfo.ValidateForNewspaperType(_parsedIssueInfo, _newspaper, false);
            ExceptionVerification.ExpectedWarns(0);
        }
    }
}
