using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.AutoTagging;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.TvTests.NewspaperServiceTests
{
    [TestFixture]
    public class UpdateNewspaperFixture : CoreTest<NewspaperService>
    {
        private Newspaper _fakeNewspaper;
        private Newspaper _existingNewspaper;

        [SetUp]
        public void Setup()
        {
            _fakeNewspaper = Builder<Newspaper>.CreateNew().Build();
            _existingNewspaper = Builder<Newspaper>.CreateNew().Build();

            _fakeNewspaper.Seasons = new List<Season>
            {
                new Season { SeasonNumber = 1, Monitored = true },
                new Season { SeasonNumber = 2, Monitored = true }
            };

            _existingNewspaper.Seasons = new List<Season>
            {
                new Season { SeasonNumber = 1, Monitored = true },
                new Season { SeasonNumber = 2, Monitored = true }
            };

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(It.IsAny<Newspaper>()))
                .Returns(new AutoTaggingChanges());

            Mocker.GetMock<INewspaperRepository>()
                .Setup(s => s.Update(It.IsAny<Newspaper>()))
                .Returns<Newspaper>(r => r);
        }

        private void GivenExistingNewspaper()
        {
            Mocker.GetMock<INewspaperRepository>()
                  .Setup(s => s.Get(It.IsAny<int>()))
                  .Returns(_existingNewspaper);
        }

        [Test]
        public void should_not_update_issues_if_season_hasnt_changed()
        {
            GivenExistingNewspaper();

            Subject.UpdateNewspaper(_fakeNewspaper);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.SetIssueMonitoredBySeason(_fakeNewspaper.Id, It.IsAny<int>(), It.IsAny<bool>()), Times.Never());
        }

        [Test]
        public void should_update_newspaper_when_it_changes()
        {
            GivenExistingNewspaper();
            var seasonNumber = 1;
            var monitored = false;

            _fakeNewspaper.Seasons.Single(s => s.SeasonNumber == seasonNumber).Monitored = monitored;

            Subject.UpdateNewspaper(_fakeNewspaper);

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.SetIssueMonitoredBySeason(_fakeNewspaper.Id, seasonNumber, monitored), Times.Once());

            Mocker.GetMock<IIssueService>()
                  .Verify(v => v.SetIssueMonitoredBySeason(_fakeNewspaper.Id, It.IsAny<int>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_add_and_remove_tags()
        {
            GivenExistingNewspaper();
            var seasonNumber = 1;
            var monitored = false;

            _fakeNewspaper.Tags = new HashSet<int> { 1, 2 };
            _fakeNewspaper.Seasons.Single(s => s.SeasonNumber == seasonNumber).Monitored = monitored;

            Mocker.GetMock<IAutoTaggingService>()
                .Setup(s => s.GetTagChanges(_fakeNewspaper))
                .Returns(new AutoTaggingChanges
                {
                    TagsToAdd = new HashSet<int> { 3 },
                    TagsToRemove = new HashSet<int> { 1 }
                });

            var result = Subject.UpdateNewspaper(_fakeNewspaper);

            result.Tags.Should().BeEquivalentTo(new[] { 2, 3 });
        }
    }
}
