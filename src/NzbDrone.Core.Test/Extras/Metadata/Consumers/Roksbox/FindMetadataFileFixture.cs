using System.IO;
using FizzWare.NBuilder;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Extras.Metadata;
using NzbDrone.Core.Extras.Metadata.Consumers.Roksbox;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Tv;
using NzbDrone.Test.Common;

namespace NzbDrone.Core.Test.Extras.Metadata.Consumers.Roksbox
{
    [TestFixture]
    public class FindMetadataFileFixture : CoreTest<RoksboxMetadata>
    {
        private Newspaper _newspaper;

        [SetUp]
        public void Setup()
        {
            _newspaper = Builder<Newspaper>.CreateNew()
                                     .With(s => s.Path = @"C:\Test\TV\The.Newspaper".AsOsAgnostic())
                                     .Build();
        }

        private void GivenXmlRootElement(string path, string rootElement)
        {
            Mocker.GetMock<IReadMetadataXmlRoot>()
                  .Setup(s => s.GetRootElementName(path))
                  .Returns(rootElement);
        }

        [Test]
        public void should_return_null_if_filename_is_not_handled()
        {
            var path = Path.Combine(_newspaper.Path, "file.jpg");

            Subject.FindMetadataFile(_newspaper, path).Should().BeNull();
        }

        [TestCase("Specials")]
        [TestCase("specials")]
        [TestCase("Season 1")]
        public void should_return_season_image(string folder)
        {
            var path = Path.Combine(_newspaper.Path, folder, folder + ".jpg");

            Subject.FindMetadataFile(_newspaper, path).Type.Should().Be(MetadataType.SeasonImage);
        }

        [TestCase(".jpg", MetadataType.IssueImage)]
        public void should_return_metadata_for_issue_if_valid_file_for_issue(string extension, MetadataType type)
        {
            var path = Path.Combine(_newspaper.Path, "the.newspaper.s01e01.issue" + extension);

            Subject.FindMetadataFile(_newspaper, path).Type.Should().Be(type);
        }

        [Test]
        public void should_return_issue_metadata_for_roksbox_xml()
        {
            var path = Path.Combine(_newspaper.Path, "the.newspaper.s01e01.issue.xml");

            GivenXmlRootElement(path, "video");

            Subject.FindMetadataFile(_newspaper, path).Type.Should().Be(MetadataType.IssueMetadata);
        }

        [TestCase("Chapters")]
        [TestCase("details")]
        [TestCase(null)]
        public void should_return_null_for_xml_that_is_not_roksbox_metadata(string rootElement)
        {
            var path = Path.Combine(_newspaper.Path, "the.newspaper.s01e01.issue_chapters.xml");

            GivenXmlRootElement(path, rootElement);

            Subject.FindMetadataFile(_newspaper, path).Should().BeNull();
        }

        [TestCase(".xml")]
        [TestCase(".jpg")]
        public void should_return_null_if_not_valid_file_for_issue(string extension)
        {
            var path = Path.Combine(_newspaper.Path, "the.newspaper.issue" + extension);

            Subject.FindMetadataFile(_newspaper, path).Should().BeNull();
        }

        [Test]
        public void should_not_return_metadata_if_image_file_is_a_thumb()
        {
            var path = Path.Combine(_newspaper.Path, "the.newspaper.s01e01.issue-thumb.jpg");

            Subject.FindMetadataFile(_newspaper, path).Should().BeNull();
        }

        [Test]
        public void should_return_newspaper_image_for_folder_jpg_in_newspaper_folder()
        {
            var path = Path.Combine(_newspaper.Path, new DirectoryInfo(_newspaper.Path).Name + ".jpg");

            Subject.FindMetadataFile(_newspaper, path).Type.Should().Be(MetadataType.NewspaperImage);
        }
    }
}
