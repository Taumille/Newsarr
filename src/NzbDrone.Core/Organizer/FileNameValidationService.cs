using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentValidation.Results;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Organizer
{
    public interface IFilenameValidationService
    {
        ValidationFailure ValidateStandardFilename(SampleResult sampleResult);
        ValidationFailure ValidateDailyFilename(SampleResult sampleResult);
        ValidationFailure ValidateAnimeFilename(SampleResult sampleResult);
    }

    public class FileNameValidationService : IFilenameValidationService
    {
        private const string ERROR_MESSAGE = "Produces invalid file names";

        public ValidationFailure ValidateStandardFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("StandardIssueFormat", ERROR_MESSAGE);
            var parsedIssueInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedIssueInfo == null)
            {
                return validationFailure;
            }

            if (parsedIssueInfo.IsDaily)
            {
                if (!ValidateAirDate(sampleResult.Issues, parsedIssueInfo))
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateSeasonAndIssueNumbers(sampleResult.Issues, parsedIssueInfo))
            {
                return validationFailure;
            }

            return null;
        }

        public ValidationFailure ValidateDailyFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("DailyIssueFormat", ERROR_MESSAGE);
            var parsedIssueInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedIssueInfo == null)
            {
                return validationFailure;
            }

            if (parsedIssueInfo.IsDaily)
            {
                if (!ValidateAirDate(sampleResult.Issues, parsedIssueInfo))
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateSeasonAndIssueNumbers(sampleResult.Issues, parsedIssueInfo))
            {
                return validationFailure;
            }

            return null;
        }

        public ValidationFailure ValidateAnimeFilename(SampleResult sampleResult)
        {
            var validationFailure = new ValidationFailure("AnimeIssueFormat", ERROR_MESSAGE);
            var parsedIssueInfo = sampleResult.FileName.Contains(Path.DirectorySeparatorChar)
                ? Parser.Parser.ParsePath(sampleResult.FileName)
                : Parser.Parser.ParseTitle(sampleResult.FileName);

            if (parsedIssueInfo == null)
            {
                return validationFailure;
            }

            if (parsedIssueInfo.IsDaily)
            {
                if (!ValidateAirDate(sampleResult.Issues, parsedIssueInfo))
                {
                    return validationFailure;
                }

                return null;
            }

            if (parsedIssueInfo.AbsoluteIssueNumbers.Any())
            {
                if (!parsedIssueInfo.AbsoluteIssueNumbers.First().Equals(sampleResult.Issues.First().AbsoluteIssueNumber))
                {
                    return validationFailure;
                }

                return null;
            }

            if (!ValidateSeasonAndIssueNumbers(sampleResult.Issues, parsedIssueInfo))
            {
                return validationFailure;
            }

            return null;
        }

        private bool ValidateSeasonAndIssueNumbers(List<Issue> issues, ParsedIssueInfo parsedIssueInfo)
        {
            if (!parsedIssueInfo.IssueNumbers.OrderBy(e => e).SequenceEqual(issues.Select(e => e.IssueNumber).OrderBy(e => e)))
            {
                return false;
            }

            return true;
        }

        private bool ValidateAirDate(List<Issue> issues, ParsedIssueInfo parsedIssueInfo)
        {
            return parsedIssueInfo.AirDate.Equals(issues.First().AirDate);
        }
    }
}
