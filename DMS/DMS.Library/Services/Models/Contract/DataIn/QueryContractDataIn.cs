using DMS.Shared.Commons;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Contract.DataIn
{
    public class QueryContractDataIn
    {
        public PageInfo PageInfo { get; set; } = new();
        // Matches part of the title, the code or the company name
        public string? Search { get; set; }
        public ContractStatus? Status { get; set; }
        public Guid? CompanyId { get; set; }
    }
}
