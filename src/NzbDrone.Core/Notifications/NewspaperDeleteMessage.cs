using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Notifications
{
    public class NewspaperDeleteMessage
    {
        public string Message { get; set; }
        public Newspaper Newspaper { get; set; }
        public bool DeletedFiles { get; set; }
        public string DeletedFilesMessage { get; set; }

        public override string ToString()
        {
            return Message;
        }

        public NewspaperDeleteMessage(Newspaper newspaper, bool deleteFiles)
        {
            Newspaper = newspaper;
            DeletedFiles = deleteFiles;
            DeletedFilesMessage = DeletedFiles ?
                "Newspaper removed and all files were deleted" :
                "Newspaper removed, files were not deleted";
            Message = newspaper.Title + " - " + DeletedFilesMessage;
        }
    }
}
