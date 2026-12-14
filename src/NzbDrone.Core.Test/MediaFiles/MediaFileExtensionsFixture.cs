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
    }
}
