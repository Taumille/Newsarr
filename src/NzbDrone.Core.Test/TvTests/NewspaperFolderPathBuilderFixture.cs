using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Organizer;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.TvTests
{
    [TestFixture]
    public class NewspaperFolderPathBuilderFixture : CoreTest<NewspaperPathBuilder>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Title = "Newspaper Title")
                                     .With(s => s.Path = @"C:\Test\TV\Newspaper.Title".AsOsAgnostic())
                                     .With(s => s.RootFolderPath = null)
                                     .Build();
        }

        public void GivenNewspaperFolderName(string name)
        {
            Mocker.GetMock<IBuildFileNames>()
                  .Setup(s => s.GetNewspaperFolder(_newspaper, null))
                  .Returns(name);
        }

        public void GivenExistingRootFolder(string rootFolder)
        {
            Mocker.GetMock<IRootFolderService>()
                  .Setup(s => s.GetBestRootFolderPath(It.IsAny<string>()))
                  .Returns(rootFolder);
        }

        [Test]
        public void should_create_new_newspaper_path()
        {
            var rootFolder = @"C:\Test\TV2".AsOsAgnostic();

            GivenNewspaperFolderName(_newspaper.Title);
            _newspaper.RootFolderPath = rootFolder;

            Subject.BuildPath(_newspaper, false).Should().Be(Path.Combine(rootFolder, _newspaper.Title));
        }

        [Test]
        public void should_reuse_existing_relative_folder_name()
        {
            var folderName = Path.GetFileName(_newspaper.Path);
            var rootFolder = @"C:\Test\TV2".AsOsAgnostic();

            GivenExistingRootFolder(Path.GetDirectoryName(_newspaper.Path));
            GivenNewspaperFolderName(_newspaper.Title);
            _newspaper.RootFolderPath = rootFolder;

            Subject.BuildPath(_newspaper, true).Should().Be(Path.Combine(rootFolder, folderName));
        }

        [Test]
        public void should_reuse_existing_relative_folder_structure()
        {
            var existingRootFolder = @"C:\Test\TV".AsOsAgnostic();
            var existingRelativePath = @"S\Newspaper.Title";
            var rootFolder = @"C:\Test\TV2".AsOsAgnostic();

            GivenExistingRootFolder(existingRootFolder);
            GivenNewspaperFolderName(_newspaper.Title);
            _newspaper.RootFolderPath = rootFolder;
            _newspaper.Path = Path.Combine(existingRootFolder, existingRelativePath);

            Subject.BuildPath(_newspaper, true).Should().Be(Path.Combine(rootFolder, existingRelativePath));
        }

        [Test]
        public void should_use_built_path_for_new_newspaper()
        {
            var rootFolder = @"C:\Test\TV2".AsOsAgnostic();

            GivenNewspaperFolderName(_newspaper.Title);
            _newspaper.RootFolderPath = rootFolder;
            _newspaper.Path = null;

            Subject.BuildPath(_newspaper, true).Should().Be(Path.Combine(rootFolder, _newspaper.Title));
        }
    }
}
