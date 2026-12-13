using System.Collections.Generic;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.HealthCheck.Checks;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Test.HealthCheck.Checks
{
    [TestFixture]
    public class RemovedNewspaperCheckFixture : CoreTest<RemovedNewspaperCheck>
    {
        private void GivenNewspaper(int amount, int deleted)
        {
            List<Newspaper> newspaper;

            if (amount == 0)
            {
                newspaper = new List<Newspaper>();
            }
            else if (deleted == 0)
            {
                newspaper = Builder<Newspaper>.CreateListOfSize(amount)
                    .All()
                    .With(v => v.Status = NewspaperStatusType.Continuing)
                    .BuildList();
            }
            else
            {
                newspaper = Builder<Newspaper>.CreateListOfSize(amount)
                    .All()
                    .With(v => v.Status = NewspaperStatusType.Continuing)
                    .Random(deleted)
                    .With(v => v.Status = NewspaperStatusType.Deleted)
                    .BuildList();
            }

            Mocker.GetMock<INewspaperService>()
                .Setup(v => v.GetNewspaperByStatus(NewspaperStatusType.Deleted))
                .Returns(newspaper.Where(v => v.Status == NewspaperStatusType.Deleted).ToList());

            Mocker.GetMock<ILocalizationService>()
                .Setup(s => s.GetLocalizedString(It.IsAny<string>()))
                .Returns("Some Warning Message");
        }

        [Test]
        public void should_return_error_if_newspaper_no_longer_on_tvdb()
        {
            GivenNewspaper(4, 1);

            Subject.Check().ShouldBeError();
        }

        [Test]
        public void should_return_error_if_multiple_newspaper_no_longer_on_tvdb()
        {
            GivenNewspaper(4, 2);

            Subject.Check().ShouldBeError();
        }

        [Test]
        public void should_return_ok_if_all_newspaper_still_on_tvdb()
        {
            GivenNewspaper(4, 0);

            Subject.Check().ShouldBeOk();
        }

        [Test]
        public void should_return_ok_if_no_newspaper_exist()
        {
            GivenNewspaper(0, 0);

            Subject.Check().ShouldBeOk();
        }
    }
}
