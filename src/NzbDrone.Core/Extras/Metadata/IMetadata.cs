using System.Collections.Generic;
using NzbDrone.Core.Extras.Metadata.Files;
using NzbDrone.Core.MediaFiles;
using NzbDrone.Core.ThingiProvider;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Extras.Metadata
{
    public interface IMetadata : IProvider
    {
        string GetFilenameAfterMove(Newspaper newspaper, IssueFile issueFile, MetadataFile metadataFile);
        MetadataFile FindMetadataFile(Newspaper newspaper, string path);
        MetadataFileResult NewspaperMetadata(Newspaper newspaper, NewspaperMetadataReason reason);
        MetadataFileResult IssueMetadata(Newspaper newspaper, IssueFile issueFile);
        List<ImageFileResult> NewspaperImages(Newspaper newspaper);
        List<ImageFileResult> SeasonImages(Newspaper newspaper, Season season);
        List<ImageFileResult> IssueImages(Newspaper newspaper, IssueFile issueFile);
    }

    public enum NewspaperMetadataReason
    {
        Scan,
        IssueFolderCreated,
        IssuesImported
    }
}
