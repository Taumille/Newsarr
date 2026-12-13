using System;
using FluentValidation.Validators;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.Validation.Paths
{
    public class NewspaperExistsValidator : PropertyValidator
    {
        private readonly INewspaperService _newspaperService;

        public NewspaperExistsValidator(INewspaperService newspaperService)
        {
            _newspaperService = newspaperService;
        }

        protected override string GetDefaultMessageTemplate() => "This newspaper has already been added";

        protected override bool IsValid(PropertyValidatorContext context)
        {
            if (context.PropertyValue == null)
            {
                return true;
            }

            var tvdbId = Convert.ToInt32(context.PropertyValue.ToString());

            return !_newspaperService.AllNewspaperTvdbIds().ContainsValue(tvdbId);
        }
    }
}
