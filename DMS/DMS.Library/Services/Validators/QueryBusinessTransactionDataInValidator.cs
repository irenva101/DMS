using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class QueryBusinessTransactionDataInValidator : AbstractValidator<QueryBusinessTransactionDataIn>
    {
        public QueryBusinessTransactionDataInValidator()
        {
            RuleFor(x => x.PageInfo).NotNull();
            RuleFor(x => x.PageInfo.Page).GreaterThanOrEqualTo(1).When(x => x.PageInfo != null);
            RuleFor(x => x.PageInfo.PageSize).InclusiveBetween(1, 100).When(x => x.PageInfo != null);
            RuleFor(x => x.Status).IsInEnum();
        }
    }
}
