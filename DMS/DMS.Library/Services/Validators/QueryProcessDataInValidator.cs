using DMS.Library.Services.Models.Process.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class QueryProcessDataInValidator : AbstractValidator<QueryProcessDataIn>
    {
        public QueryProcessDataInValidator()
        {
            RuleFor(x => x.PageInfo).NotNull();
            RuleFor(x => x.PageInfo.Page).GreaterThanOrEqualTo(1).When(x => x.PageInfo != null);
            RuleFor(x => x.PageInfo.PageSize).InclusiveBetween(1, 100).When(x => x.PageInfo != null);
            RuleFor(x => x.Status).IsInEnum();
        }
    }
}
