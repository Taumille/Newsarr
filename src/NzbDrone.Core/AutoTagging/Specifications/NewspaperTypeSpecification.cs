using FluentValidation;
using NzbDrone.Core.Annotations;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.AutoTagging.Specifications
{
    public class NewspaperTypeSpecificationValidator : AbstractValidator<NewspaperTypeSpecification>
    {
        public NewspaperTypeSpecificationValidator()
        {
            RuleFor(c => (NewspaperTypes)c.Value).IsInEnum();
        }
    }

    public class NewspaperTypeSpecification : AutoTaggingSpecificationBase
    {
        private static readonly NewspaperTypeSpecificationValidator Validator = new NewspaperTypeSpecificationValidator();

        public override int Order => 2;
        public override string ImplementationName => "Newspaper Type";

        [FieldDefinition(1, Label = "AutoTaggingSpecificationNewspaperType", Type = FieldType.Select, SelectOptions = typeof(NewspaperTypes))]
        public int Value { get; set; }

        protected override bool IsSatisfiedByWithoutNegate(Newspaper newspaper)
        {
            return (int)newspaper.NewspaperType == Value;
        }

        public override NzbDroneValidationResult Validate()
        {
            return new NzbDroneValidationResult(Validator.Validate(this));
        }
    }
}
