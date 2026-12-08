using DMS.Shared.Commons;

namespace DMS.Library.Services.Models.Bill.DataIn
{
    public class QueryBillDataIn
    {
        public PageInfo PageInfo { get; set; } = new();
        // Matches part of the code
        public string? Search { get; set; }
        public Guid? CompanyId { get; set; }
        // By LastUpdateTime; Descending is newest first
        public SortingType Sorting { get; set; } = SortingType.Descending;
    }
}
