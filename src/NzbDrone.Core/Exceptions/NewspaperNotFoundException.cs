using NzbDrone.Common.Exceptions;

namespace NzbDrone.Core.Exceptions
{
    public class NewspaperNotFoundException : NzbDroneException
    {
        public int TvdbNewspaperId { get; set; }

        public NewspaperNotFoundException(int tvdbNewspaperId)
            : base(string.Format("Newspaper with tvdbid {0} was not found, it may have been removed from TheTVDB.", tvdbNewspaperId))
        {
            TvdbNewspaperId = tvdbNewspaperId;
        }

        public NewspaperNotFoundException(int tvdbNewspaperId, string message, params object[] args)
            : base(message, args)
        {
            TvdbNewspaperId = tvdbNewspaperId;
        }

        public NewspaperNotFoundException(int tvdbNewspaperId, string message)
            : base(message)
        {
            TvdbNewspaperId = tvdbNewspaperId;
        }
    }
}
