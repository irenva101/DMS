using DMS.Library.Services.Models.Distribution.DataIn;
using FluentValidation;

namespace DMS.Library.Services.Validators
{
    public class QueryDistributionDataInValidator : AbstractValidator<QueryDistributionDataIn>
    {
        public QueryDistributionDataInValidator()
        {
            Include(new QueryProcessDataInValidator());
            RuleFor(x => x.CustomerType).IsInEnum();
        }
    }
}
