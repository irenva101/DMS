using DMS.Library.Services.Models.Process.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class CreateProcessDataInValidator : AbstractValidator<CreateProcessDataIn>
    {
        public CreateProcessDataInValidator()
        {
            RuleFor(x => x.CompanyName)
                .NotEmpty()
                .When(x => x.CompanyId == null)
                .WithMessage("Choose a company or enter the name of a new one.");
            RuleFor(x => x.CompanyName).MaximumLength(200);
            RuleFor(x => x.CountryCode)
                .Matches("^[A-Za-z]{2}$")
                .WithMessage("The country code must have two letters, e.g. DE.");
            RuleFor(x => x.StepDefinitionId).NotEmpty();
            RuleFor(x => x.File).NotNull().WithMessage("The file is empty.");
            RuleFor(x => x.File).SetValidator(new FormFileValidator()).When(x => x.File != null);
        }
    }
}
