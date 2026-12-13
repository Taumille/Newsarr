using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Lifecycle;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests.NewspaperServiceTests
{
    [TestFixture]
    public class ClearStalePendingPathFixture : CoreTest<NewspaperService>
    {
        [SetUp]
        public void Setup()
        {
            Mocker.GetMock<IManageCommandQueue>()
                .Setup(s => s.All())
                .Returns(new List<CommandModel>());
        }

        [Test]
        public void should_clear_stale_pending_path_with_no_backing_command()
        {
            var staleNewspaper = Builder<Newspaper>.CreateNew()
                .With(s => s.PendingPath = @"C:\Test\destination".AsOsAgnostic())
                .Build();

            Mocker.GetMock<INewspaperRepository>()
                .Setup(s => s.All())
                .Returns(new List<Newspaper> { staleNewspaper });

            Subject.Handle(new ApplicationStartedEvent());

            staleNewspaper.PendingPath.Should().BeNull();

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<INewspaperRepository>()
                .Verify(v => v.SetFields(It.Is<IList<Newspaper>>(l => l.Contains(staleNewspaper)), It.IsAny<Expression<Func<Newspaper, object>>>()), Times.Once());
        }

        [Test]
        public void should_not_clear_pending_path_with_a_genuine_pending_move()
        {
            var genuineNewspaper = Builder<Newspaper>.CreateNew()
                .With(s => s.PendingPath = @"C:\Test\destination".AsOsAgnostic())
                .Build();

            Mocker.GetMock<INewspaperRepository>()
                .Setup(s => s.All())
                .Returns(new List<Newspaper> { genuineNewspaper });

            Mocker.GetMock<IManageCommandQueue>()
                .Setup(s => s.All())
                .Returns(new List<CommandModel>
                {
                    new CommandModel
                    {
                        Status = CommandStatus.Started,
                        Body = new MoveNewspaperCommand { NewspaperId = genuineNewspaper.Id }
                    }
                });

            Subject.Handle(new ApplicationStartedEvent());

            genuineNewspaper.PendingPath.Should().Be(@"C:\Test\destination".AsOsAgnostic());

            Mocker.GetMock<INewspaperRepository>()
                .Verify(v => v.SetFields(It.IsAny<IList<Newspaper>>(), It.IsAny<Expression<Func<Newspaper, object>>>()), Times.Never());
        }
    }
}
