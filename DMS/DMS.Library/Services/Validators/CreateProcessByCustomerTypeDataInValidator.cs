using DMS.Library.Services.Models.Process.DataIn;
using DMS.Shared.Constants;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class CreateProcessByCustomerTypeDataInValidator : AbstractValidator<CreateProcessByCustomerTypeDataIn>
    {
        public CreateProcessByCustomerTypeDataInValidator()
        {
            Include(new CreateProcessDataInValidator());
            RuleFor(x => x.CustomerType).IsInEnum();
            RuleFor(x => x.CountryCode)
                .NotEmpty()
                .When(x => x.CustomerType == CustomerType.Foreign && x.CompanyId == null)
                .WithMessage("Enter the country of the new foreign customer.");
            RuleFor(x => x.CountryCode)
                .Must(code => !string.Equals(code, "RS", StringComparison.OrdinalIgnoreCase))
                .When(x => x.CustomerType == CustomerType.Foreign)
                .WithMessage("A foreign customer can't be from Serbia.");
            RuleFor(x => x.CountryCode)
                .Empty()
                .When(x => x.CustomerType == CustomerType.Domestic)
                .WithMessage("A domestic customer is always from Serbia.");
        }
    }
}
