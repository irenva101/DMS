using DMS.Shared.Commons;

namespace DMS.Library.Services.Models.FormTemplate.DataIn
{
    public class QueryFormDataIn
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        // Matches part of the name
        public string? Search { get; set; }
        // Exact category; empty means all
        public string? Category { get; set; }
        // By LastUpdateTime; Descending is newest first
        public SortingType Sorting { get; set; } = SortingType.Descending;
    }
}
