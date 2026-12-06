using Microsoft.AspNetCore.Http;

namespace DMS.Library.Services.Models.Contract.DataIn
{
    public class CreateContractDataIn
    {
        // An existing company; when empty, CompanyName is used and the company is created if it doesn't exist
        public Guid? CompanyId { get; set; }
        public string? CompanyName { get; set; }
        public string Title { get; set; }
        // DateTime, not DateOnly: the generated client sends form dates as ISO date-times; only the date is kept
        public DateTime SignedDate { get; set; }
        // Empty for an open-ended contract
        public DateTime? ExpiryDate { get; set; }
        public decimal? Value { get; set; }
        public string Currency { get; set; }
        // A contract is saved only together with its file
        public IFormFile File { get; set; }
    }
}
