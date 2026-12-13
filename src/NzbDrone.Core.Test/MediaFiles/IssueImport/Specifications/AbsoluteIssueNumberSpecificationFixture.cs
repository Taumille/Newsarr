using System;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles.IssueImport.Specifications;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.MediaFiles.IssueImport.Specifications
{
    [TestFixture]
    public class AbsoluteIssueNumberSpecificationFixture : CoreTest<AbsoluteIssueNumberSpecification>
    {
        private Newspaper _newspaper;
        private LocalIssue _localIssue;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.NewspaperType = NewspaperTypes.Anime)
                                     .With(s => s.Path = @"C:\Test\TV\30 Rock".AsOsAgnostic())
                                     .Build();

            var issues = Builder<Issue>.CreateListOfSize(1)
                                           .All()
                                           .With(e => e.SeasonNumber = 1)
                                           .With(e => e.AirDateUtc = DateTime.UtcNow)
                                           .Build()
                                           .ToList();

            _localIssue = new LocalIssue
                                {
                                    Path = @"C:\Test\Unsorted\30 Rock\30.rock.s01e01.avi".AsOsAgnostic(),
                                    Issues = issues,
                                    Newspaper = _newspaper
                                };

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresAbsoluteIssueNumber())
                  .Returns(true);
        }

        [Test]
        public void should_reject_when_absolute_issue_number_is_null()
        {
            _localIssue.Issues.First().AbsoluteIssueNumber = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeFalse();
        }

        [Test]
        public void should_accept_when_did_not_air_recently_but_absolute_issue_number_is_null()
        {
            _localIssue.Issues.First().AirDateUtc = DateTime.UtcNow.AddDays(-7);
            _localIssue.Issues.First().AbsoluteIssueNumber = null;

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }

        [Test]
        public void should_accept_when_absolute_issue_number_is_not_required()
        {
            _localIssue.Issues.First().AbsoluteIssueNumber = null;

            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.RequiresAbsoluteIssueNumber())
                  .Returns(false);

            Subject.IsSatisfiedBy(_localIssue, null).Accepted.Should().BeTrue();
        }
    }
}
