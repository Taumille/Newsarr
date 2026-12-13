using System;

namespace NzbDrone.Common.Exceptions
{
    public class NewsarrStartupException : NzbDroneException
    {
        public NewsarrStartupException(string message, params object[] args)
            : base("Newsarr failed to start: " + string.Format(message, args))
        {
        }

        public NewsarrStartupException(string message)
            : base("Newsarr failed to start: " + message)
        {
        }

        public NewsarrStartupException()
            : base("Newsarr failed to start")
        {
        }

        public NewsarrStartupException(Exception innerException, string message, params object[] args)
            : base("Newsarr failed to start: " + string.Format(message, args), innerException)
        {
        }

        public NewsarrStartupException(Exception innerException, string message)
            : base("Newsarr failed to start: " + message, innerException)
        {
        }

        public NewsarrStartupException(Exception innerException)
            : base("Newsarr failed to start: " + innerException.Message)
        {
        }
    }
}
