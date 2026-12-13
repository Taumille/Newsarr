using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Housekeeping.Housekeepers;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.Housekeeping.Housekeepers
{
    [TestFixture]
    public class UpdateCleanTitleForNewspaperFixture : CoreTest<UpdateCleanTitleForNewspaper>
    {
        [Test]
        public void should_update_clean_title()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Title = "Full Title")
                                        .With(s => s.CleanTitle = "unclean")
                                        .Build();

            Mocker.GetMock<INewspaperRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { newspaper });

            Subject.Clean();

            Mocker.GetMock<INewspaperRepository>()
                .Verify(v => v.Update(It.Is<Newspaper>(s => s.CleanTitle == "fulltitle")), Times.Once());
        }

        [Test]
        public void should_not_update_unchanged_title()
        {
            var newspaper = Builder<Newspaper>.CreateNew()
                                        .With(s => s.Title = "Full Title")
                                        .With(s => s.CleanTitle = "fulltitle")
                                        .Build();

            Mocker.GetMock<INewspaperRepository>()
                 .Setup(s => s.All())
                 .Returns(new[] { newspaper });

            Subject.Clean();

            Mocker.GetMock<INewspaperRepository>()
                .Verify(v => v.Update(It.Is<Newspaper>(s => s.CleanTitle == "fulltitle")), Times.Never());
        }
    }
}
