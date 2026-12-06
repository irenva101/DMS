using DMS.Library.Constants;
using DMS.Library.Services.Models.Contract.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class CreateContractDataInValidator : AbstractValidator<CreateContractDataIn>
    {
        public CreateContractDataInValidator()
        {
            RuleFor(x => x.CompanyName)
                .NotEmpty()
                .When(x => x.CompanyId == null)
                .WithMessage("Choose a company or enter the name of a new one.");
            RuleFor(x => x.CompanyName).MaximumLength(200);
            RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
            RuleFor(x => x.SignedDate).NotEmpty();
            RuleFor(x => x.ExpiryDate)
                .GreaterThanOrEqualTo(x => x.SignedDate)
                .When(x => x.ExpiryDate != null)
                .WithMessage("The contract can't expire before it is signed.");
            RuleFor(x => x.Value).GreaterThanOrEqualTo(0).When(x => x.Value != null);
            RuleFor(x => x.Currency)
                .Must(currency => ContractCurrency.All.Contains(currency))
                .WithMessage($"The currency must be one of: {string.Join(", ", ContractCurrency.All)}.");
            RuleFor(x => x.File).NotNull().WithMessage("The file is empty.");
            RuleFor(x => x.File).SetValidator(new FormFileValidator()).When(x => x.File != null);
        }
    }
}
