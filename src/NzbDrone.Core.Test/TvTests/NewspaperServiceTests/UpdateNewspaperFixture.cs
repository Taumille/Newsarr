using System.Collections.Generic;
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
        public void should_add_and_remove_tags()
        {
            GivenExistingNewspaper();

            _fakeNewspaper.Tags = new HashSet<int> { 1, 2 };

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
