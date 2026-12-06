using DMS.Shared.Commons;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Process.DataIn
{
    public class QueryProcessDataIn
    {
        public PageInfo PageInfo { get; set; } = new();
        // Matches part of the company name or the code
        public string? Search { get; set; }
        public ProcessStatus? Status { get; set; }
        public Guid? CompanyId { get; set; }
    }
}
