using FluentValidation;
using FluentValidation.Results;
using NzbDrone.Core.Validation.Paths;

namespace NzbDrone.Core.Tv
{
    public interface IAddNewspaperValidator
    {
        ValidationResult Validate(Newspaper instance);
    }

    public class AddNewspaperValidator : AbstractValidator<Newspaper>, IAddNewspaperValidator
    {
        public AddNewspaperValidator(RootFolderValidator rootFolderValidator,
                                  NewspaperPathValidator newspaperPathValidator,
                                  NewspaperAncestorValidator newspaperAncestorValidator)
        {
            RuleFor(c => c.Path).Cascade(CascadeMode.Stop)
                .IsValidPath()
                                .SetValidator(rootFolderValidator)
                                .SetValidator(newspaperPathValidator)
                                .SetValidator(newspaperAncestorValidator);
        }
    }
}
