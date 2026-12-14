using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MediaFiles;

namespace NzbDrone.Core.Test.MediaFiles
{
    [TestFixture]
    public class MediaFileExtensionsFixture
    {
        [TestCase(".pdf")]
        [TestCase(".epub")]
        [TestCase(".mobi")]
        [TestCase(".cbr")]
        [TestCase(".cbz")]
        public void should_recognise_document_extensions(string extension)
        {
            MediaFileExtensions.Extensions.Should().Contain(extension);
        }

        [TestCase(".pdf")]
        [TestCase(".epub")]
        [TestCase(".mobi")]
        [TestCase(".cbr")]
        [TestCase(".cbz")]
        public void should_identify_document_extensions(string extension)
        {
            MediaFileExtensions.DocumentExtensions.Should().Contain(extension);
        }

        [TestCase(".pdf")]
        [TestCase(".epub")]
        [TestCase(".mobi")]
        [TestCase(".cbr")]
        [TestCase(".cbz")]
        public void document_extensions_should_not_be_probeable(string extension)
        {
            MediaFileExtensions.DiskExtensions.Should().NotContain(extension);
            MediaFileExtensions.StreamingExtensions.Should().NotContain(extension);
        }
    }
}
