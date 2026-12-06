using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class CreateBusinessTransactionDataInValidator : AbstractValidator<CreateBusinessTransactionDataIn>
    {
        public CreateBusinessTransactionDataInValidator()
        {
            RuleFor(x => x.CompanyName)
                .NotEmpty()
                .When(x => x.CompanyId == null)
                .WithMessage("Choose a company or enter the name of a new one.");
            RuleFor(x => x.CompanyName).MaximumLength(200);
        }
    }
}
