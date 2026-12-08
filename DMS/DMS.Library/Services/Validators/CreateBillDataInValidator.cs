using DMS.Library.Constants;
using DMS.Library.Services.Models.Bill.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class CreateBillDataInValidator : AbstractValidator<CreateBillDataIn>
    {
        public CreateBillDataInValidator()
        {
            Include(new CreateProcessDataInValidator());
            RuleFor(x => x.Amount).GreaterThan(0);
            RuleFor(x => x.Currency)
                .Must(currency => ContractCurrency.All.Contains(currency))
                .WithMessage($"The currency must be one of: {string.Join(", ", ContractCurrency.All)}.");
            RuleFor(x => x.IssueDate).NotEmpty();
            RuleFor(x => x.MaturityDate)
                .GreaterThanOrEqualTo(x => x.IssueDate)
                .WithMessage("The bill can't mature before it is issued.");
        }
    }
}
