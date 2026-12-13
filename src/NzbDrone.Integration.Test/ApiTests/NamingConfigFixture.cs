using FluentAssertions;
using NUnit.Framework;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class NamingConfigFixture : IntegrationTest
    {
        [Test]
        public void should_be_able_to_get()
        {
            NamingConfig.GetSingle().Should().NotBeNull();
        }

        [Test]
        public void should_be_able_to_get_by_id()
        {
            var config = NamingConfig.GetSingle();
            NamingConfig.Get(config.Id).Should().NotBeNull();
            NamingConfig.Get(config.Id).Id.Should().Be(config.Id);
        }

        [Test]
        public void should_be_able_to_update()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = false;
            config.StandardIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";
            config.DailyIssueFormat = "{Newspaper Title} - {Air-Date} - {Issue Title}";
            config.AnimeIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";

            var result = NamingConfig.Put(config);
            result.RenameIssues.Should().BeFalse();
            result.StandardIssueFormat.Should().Be(config.StandardIssueFormat);
            result.DailyIssueFormat.Should().Be(config.DailyIssueFormat);
            result.AnimeIssueFormat.Should().Be(config.AnimeIssueFormat);
        }

        [Test]
        public void should_get_bad_request_if_standard_format_is_empty()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = true;
            config.StandardIssueFormat = "";
            config.DailyIssueFormat = "{Newspaper Title} - {Air-Date} - {Issue Title}";
            config.AnimeIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_standard_format_doesnt_contain_season_and_issue()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = true;
            config.StandardIssueFormat = "{season}";
            config.DailyIssueFormat = "{Newspaper Title} - {Air-Date} - {Issue Title}";
            config.AnimeIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_daily_format_doesnt_contain_season_and_issue_or_air_date()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = true;
            config.StandardIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";
            config.DailyIssueFormat = "{Newspaper Title} - {season} - {Issue Title}";
            config.AnimeIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_anime_format_doesnt_contain_season_and_issue_or_absolute()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = false;
            config.StandardIssueFormat = "{Newspaper Title} - {season}x{issue:00} - {Issue Title}";
            config.DailyIssueFormat = "{Newspaper Title} - {Air-Date} - {Issue Title}";
            config.AnimeIssueFormat = "{Newspaper Title} - {season} - {Issue Title}";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_not_require_format_when_rename_issues_is_false()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = false;
            config.StandardIssueFormat = "";
            config.DailyIssueFormat = "";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_require_format_when_rename_issues_is_true()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = true;
            config.StandardIssueFormat = "";
            config.DailyIssueFormat = "";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }

        [Test]
        public void should_get_bad_request_if_newspaper_folder_format_does_not_contain_newspaper_title()
        {
            var config = NamingConfig.GetSingle();
            config.RenameIssues = true;
            config.NewspaperFolderFormat = "This and That";

            var errors = NamingConfig.InvalidPut(config);
            errors.Should().NotBeNull();
        }
    }
}
