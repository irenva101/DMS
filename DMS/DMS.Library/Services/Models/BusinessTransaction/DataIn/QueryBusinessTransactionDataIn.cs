using DMS.Shared.Commons;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.BusinessTransaction.DataIn
{
    public class QueryBusinessTransactionDataIn
    {
        public PageInfo PageInfo { get; set; } = new();
        // Matches part of the company name or the code
        public string? Search { get; set; }
        public BusinessTransactionStatus? Status { get; set; }
        public Guid? CompanyId { get; set; }
    }
}
