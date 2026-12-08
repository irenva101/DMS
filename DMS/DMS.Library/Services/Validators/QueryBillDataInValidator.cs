using DMS.Library.Services.Models.Bill.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class QueryBillDataInValidator : AbstractValidator<QueryBillDataIn>
    {
        public QueryBillDataInValidator()
        {
            RuleFor(x => x.PageInfo).NotNull();
            RuleFor(x => x.PageInfo.Page).GreaterThanOrEqualTo(1).When(x => x.PageInfo != null);
            RuleFor(x => x.PageInfo.PageSize).InclusiveBetween(1, 100).When(x => x.PageInfo != null);
            RuleFor(x => x.Sorting).IsInEnum();
        }
    }
}
