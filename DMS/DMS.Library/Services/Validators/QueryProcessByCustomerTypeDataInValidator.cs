using DMS.Library.Services.Models.Process.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class QueryProcessByCustomerTypeDataInValidator : AbstractValidator<QueryProcessByCustomerTypeDataIn>
    {
        public QueryProcessByCustomerTypeDataInValidator()
        {
            Include(new QueryProcessDataInValidator());
            RuleFor(x => x.CustomerType).IsInEnum();
        }
    }
}
