using NzbDrone.Common.Messaging;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles.Events
{
    public class NewspaperScanSkippedEvent : IEvent
    {
        public Newspaper Newspaper { get; private set; }
        public NewspaperScanSkippedReason Reason { get; set; }

        public NewspaperScanSkippedEvent(Newspaper newspaper, NewspaperScanSkippedReason reason)
        {
            Newspaper = newspaper;
            Reason = reason;
        }
    }

    public enum NewspaperScanSkippedReason
    {
        RootFolderDoesNotExist,
        RootFolderIsEmpty,
        NeverRescanAfterRefresh,
        RescanAfterManualRefreshOnly
    }
}
