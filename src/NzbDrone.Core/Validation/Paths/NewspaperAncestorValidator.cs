using System.Linq;
using FluentValidation.Validators;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Validation.Paths
{
    public class NewspaperAncestorValidator : PropertyValidator
    {
        private readonly INewspaperService _newspaperService;

        public NewspaperAncestorValidator(INewspaperService newspaperService)
        {
            _newspaperService = newspaperService;
        }

        protected override string GetDefaultMessageTemplate() => "Path '{path}' is an ancestor of an existing newspaper";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            context.MessageFormatter.AppendArgument("path", context.PropertyValue.ToString());

            return !_newspaperService.GetAllNewspaperPaths().Any(s => context.PropertyValue.ToString().IsParentPath(s.Value));
        }
    }
}
