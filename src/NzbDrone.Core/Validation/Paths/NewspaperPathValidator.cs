using System.Linq;
using FluentValidation.Validators;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Validation.Paths
{
    public class NewspaperPathValidator : PropertyValidator
    {
        private readonly INewspaperService _newspaperService;

        public NewspaperPathValidator(INewspaperService newspaperService)
        {
            _newspaperService = newspaperService;
        }

        protected override string GetDefaultMessageTemplate() => "Path '{path}' is already configured for another newspaper";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", context.PropertyValue.ToString());

            dynamic instance = context.ParentContext.InstanceToValidate;
            var instanceId = (int)instance.Id;

            // Skip the path for this newspaper and any invalid paths
            return !_newspaperService.GetAllNewspaperPaths().Any(s => s.Key != instanceId &&
                                                                s.Value.IsPathValid(PathValidationType.CurrentOs) &&
                                                                s.Value.PathEquals(context.PropertyValue.ToString()));
        }
    }
}
