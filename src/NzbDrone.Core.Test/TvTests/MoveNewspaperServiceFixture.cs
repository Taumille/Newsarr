using System.Collections.Generic;
using System.IO;
using System.Linq;
using FizzWare.NBuilder;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Tv.Commands;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class MoveNewspaperServiceFixture : CoreTest<MoveNewspaperService>
    {
        private Newspaper _newspaper;
        private MoveNewspaperCommand _command;
        private BulkMoveNewspaperCommand _bulkCommand;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>
                .CreateNew()
                .Build();

            _command = new MoveNewspaperCommand
                       {
                           NewspaperId = 1,
                           SourcePath = @"C:\Test\TV\Newspaper".AsOsAgnostic(),
                           DestinationPath = @"C:\Test\TV2\Newspaper".AsOsAgnostic()
                       };

            _bulkCommand = new BulkMoveNewspaperCommand
                       {
                           Newspaper = new List<BulkMoveNewspaper>
                                    {
                                        new BulkMoveNewspaper
                                        {
                                            NewspaperId = 1,
                                            SourcePath = @"C:\Test\TV\Newspaper".AsOsAgnostic()
                                        }
                                    },
                           DestinationRootFolder = @"C:\Test\TV2".AsOsAgnostic()
                       };

            Mocker.GetMock<INewspaperService>()
                  .Setup(s => s.GetNewspaper(It.IsAny<int>()))
                  .Returns(_newspaper);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(true);
        }

        private void GivenFailedMove()
        {
            Mocker.GetMock<IDiskTransferService>()
                  .Setup(s => s.TransferFolder(It.IsAny<string>(), It.IsAny<string>(), TransferMode.Move))
                  .Throws<IOException>();
        }

        [Test]
        public void should_log_error_when_move_throws_an_exception()
        {
            GivenFailedMove();

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);
        }

        [Test]
        public void should_revert_newspaper_path_on_error()
        {
            GivenFailedMove();

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.IsAny<Newspaper>(), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_newspaper_path_after_successful_move()
        {
            Subject.Execute(_command);

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFolder(_command.SourcePath, _command.DestinationPath, TransferMode.Move), Times.Once());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Path == _command.DestinationPath), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_use_destination_path()
        {
            Subject.Execute(_command);

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFolder(_command.SourcePath, _command.DestinationPath, TransferMode.Move), Times.Once());

            Mocker.GetMock<IBuildFileNames>()
                  .Verify(v => v.GetNewspaperFolder(It.IsAny<Newspaper>(), null), Times.Never());
        }

        [Test]
        public void should_build_new_path_when_root_folder_is_provided()
        {
            var newspaperFolder = "Newspaper";
            var expectedPath = Path.Combine(_bulkCommand.DestinationRootFolder, newspaperFolder);

            Mocker.GetMock<IBuildFileNames>()
                    .Setup(s => s.GetNewspaperFolder(It.IsAny<Newspaper>(), null))
                    .Returns(newspaperFolder);

            Subject.Execute(_bulkCommand);

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFolder(_bulkCommand.Newspaper.First().SourcePath, expectedPath, TransferMode.Move), Times.Once());
        }

        [Test]
        public void should_skip_newspaper_folder_if_it_does_not_exist_and_update_path_when_destination_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_command.SourcePath))
                  .Returns(false);

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(_command.DestinationPath))
                  .Returns(true);

            Subject.Execute(_command);

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFolder(_command.SourcePath, _command.DestinationPath, TransferMode.Move), Times.Never());

            Mocker.GetMock<IBuildFileNames>()
                  .Verify(v => v.GetNewspaperFolder(It.IsAny<Newspaper>(), null), Times.Never());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Path == _command.DestinationPath), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_path_to_destination_if_neither_source_nor_destination_folder_exists()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(false);

            Subject.Execute(_command);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<IDiskTransferService>()
                  .Verify(v => v.TransferFolder(_command.SourcePath, _command.DestinationPath, TransferMode.Move), Times.Never());

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Path == _command.DestinationPath && s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_update_path_to_destination_when_source_path_is_invalid()
        {
            _command.SourcePath = string.Empty;

            Subject.Execute(_command);

            ExceptionVerification.ExpectedWarns(1);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.Path == _command.DestinationPath), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_pending_path_after_successful_move()
        {
            _newspaper.PendingPath = _command.DestinationPath;

            Subject.Execute(_command);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_pending_path_after_failed_move()
        {
            GivenFailedMove();
            _newspaper.PendingPath = _command.DestinationPath;

            Subject.Execute(_command);

            ExceptionVerification.ExpectedErrors(1);

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }

        [Test]
        public void should_clear_pending_path_when_already_at_destination()
        {
            _newspaper.PendingPath = _command.DestinationPath;

            Mocker.GetMock<IDiskProvider>()
                  .Setup(s => s.FolderExists(It.IsAny<string>()))
                  .Returns(true);

            Subject.Execute(new MoveNewspaperCommand
            {
                NewspaperId = 1,
                SourcePath = _command.SourcePath,
                DestinationPath = _command.SourcePath
            });

            Mocker.GetMock<INewspaperService>()
                  .Verify(v => v.UpdateNewspaper(It.Is<Newspaper>(s => s.PendingPath == null), It.IsAny<bool>(), It.IsAny<bool>()), Times.Once());
        }
    }
}
