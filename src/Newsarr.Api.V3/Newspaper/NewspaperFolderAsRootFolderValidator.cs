using System;
using System.IO;
using FluentValidation.Validators;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Organizer;

namespace Newsarr.Api.V3.Newspaper
{
    public class NewspaperFolderAsRootFolderValidator : PropertyValidator
    {
        private readonly IBuildFileNames _fileNameBuilder;

        public NewspaperFolderAsRootFolderValidator(IBuildFileNames fileNameBuilder)
        {
            _fileNameBuilder = fileNameBuilder;
        }

        protected override string GetDefaultMessageTemplate() => "Root folder path '{rootFolderPath}' contains newspaper folder '{newspaperFolder}'";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            if (context.InstanceToValidate is not NewspaperResource newspaperResource)
            {
                return true;
            }

            var rootFolderPath = context.PropertyValue.ToString();

            if (rootFolderPath.IsNullOrWhiteSpace())
            {
                return true;
            }

            var rootFolder = new DirectoryInfo(rootFolderPath!).Name;
            var newspaper = newspaperResource.ToModel();
            var newspaperFolder = _fileNameBuilder.GetNewspaperFolder(newspaper);

            context.MessageFormatter.AppendArgument("rootFolderPath", rootFolderPath);
            context.MessageFormatter.AppendArgument("newspaperFolder", newspaperFolder);

            if (newspaperFolder == rootFolder)
            {
                return false;
            }

            var distance = newspaperFolder.LevenshteinDistance(rootFolder);

            return distance >= Math.Max(1, newspaperFolder.Length * 0.2);
        }
    }
}
