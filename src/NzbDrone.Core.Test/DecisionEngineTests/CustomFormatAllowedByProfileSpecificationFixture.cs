using System;
using System.Collections.Generic;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.CustomFormats;
using NzbDrone.Core.DecisionEngine.Specifications;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Test.CustomFormats;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.DecisionEngineTests
{
    [TestFixture]

    public class CustomFormatAllowedByProfileSpecificationFixture : CoreTest<CustomFormatAllowedbyProfileSpecification>
    {
        private RemoteIssue _remoteIssue;

        private CustomFormat _format1;
        private CustomFormat _format2;

        [SetUp]
        public void Setup()
        {
            _format1 = new CustomFormat("Awesome Format");
            _format1.Id = 1;

            _format2 = new CustomFormat("Cool Format");
            _format2.Id = 2;

            var fakeNewspaper = Builder<Newspaper>.CreateNew()
                .With(c => c.QualityProfile = new QualityProfile
                {
                    Cutoff = Quality.Bluray1080p.Id,
                    MinFormatScore = 1
                })
                .Build();

            _remoteIssue = new RemoteIssue
            {
                Newspaper = fakeNewspaper,
                ParsedIssueInfo = new ParsedIssueInfo { Quality = new QualityModel(Quality.DVD, new Revision(version: 2)) },
            };

            CustomFormatsTestHelpers.GivenCustomFormats(_format1, _format2);
        }

        [Test]
        public void should_allow_if_format_score_greater_than_min()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { _format1 };
            _remoteIssue.Newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteIssue.CustomFormatScore = _remoteIssue.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(_remoteIssue.CustomFormats);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_deny_if_format_score_not_greater_than_min()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { _format2 };
            _remoteIssue.Newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteIssue.CustomFormatScore = _remoteIssue.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(_remoteIssue.CustomFormats);

            Console.WriteLine(_remoteIssue.CustomFormatScore);
            Console.WriteLine(_remoteIssue.Newspaper.QualityProfile.Value.MinFormatScore);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_deny_if_format_score_not_greater_than_min_2()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { _format2, _format1 };
            _remoteIssue.Newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name);
            _remoteIssue.CustomFormatScore = _remoteIssue.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(_remoteIssue.CustomFormats);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_allow_if_all_format_is_defined_in_profile()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { _format2, _format1 };
            _remoteIssue.Newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteIssue.CustomFormatScore = _remoteIssue.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(_remoteIssue.CustomFormats);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_deny_if_no_format_was_parsed_and_min_score_positive()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { };
            _remoteIssue.Newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteIssue.CustomFormatScore = _remoteIssue.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(_remoteIssue.CustomFormats);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_allow_if_no_format_was_parsed_min_score_is_zero()
        {
            _remoteIssue.CustomFormats = new List<CustomFormat> { };
            _remoteIssue.Newspaper.QualityProfile.Value.FormatItems = CustomFormatsTestHelpers.GetSampleFormatItems(_format1.Name, _format2.Name);
            _remoteIssue.Newspaper.QualityProfile.Value.MinFormatScore = 0;
            _remoteIssue.CustomFormatScore = _remoteIssue.Newspaper.QualityProfile.Value.CalculateCustomFormatScore(_remoteIssue.CustomFormats);

            Subject.IsSatisfiedBy(_remoteIssue, new()).Accepted.Should().BeTrue();
        }
    }
}
