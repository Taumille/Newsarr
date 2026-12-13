using NLog;
using NzbDrone.Common.Instrumentation;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Parser
{
    public static class ValidateParsedIssueInfo
    {
        private static readonly Logger Logger = NzbDroneLogger.GetLogger(typeof(ValidateParsedIssueInfo));

        public static bool ValidateForNewspaperType(ParsedIssueInfo parsedIssueInfo, Newspaper newspaper, bool warnIfInvalid = true)
        {
            if (parsedIssueInfo.IsDaily && newspaper.NewspaperType == NewspaperTypes.Standard)
            {
                var message = $"Found daily-style issue for non-daily newspaper: {newspaper}";

                if (warnIfInvalid)
                {
                    Logger.Warn(message);
                }
                else
                {
                    Logger.Debug(message);
                }

                return false;
            }

            return true;
        }
    }
}
