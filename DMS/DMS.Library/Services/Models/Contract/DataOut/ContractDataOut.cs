using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Contract.DataOut
{
    // One row of the list
    public class ContractDataOut
    {
        public string Code { get; set; }
        public string Title { get; set; }
        public string CompanyName { get; set; }
        public DateOnly SignedDate { get; set; }
        public DateOnly? ExpiryDate { get; set; }
        public decimal? Value { get; set; }
        public string Currency { get; set; }
        public ContractStatus Status { get; set; }
        // For api/documents/{id}/download
        public Guid? DocumentId { get; set; }
        public string? FileName { get; set; }

        public ContractDataOut()
        {

        }

        // Expects Company and non-deleted Documents loaded
        public ContractDataOut(ContractEntity x, DateOnly today)
        {
            var document = x.Documents.FirstOrDefault(d => !d.IsDeleted);

            Code = x.Code;
            Title = x.Title;
            CompanyName = x.Company.Name;
            SignedDate = x.SignedDate;
            ExpiryDate = x.ExpiryDate;
            Value = x.Value;
            Currency = x.Currency;
            Status = ContractStatusRules.GetStatus(x.ExpiryDate, today);
            DocumentId = document?.DmsId;
            FileName = document?.OriginalFileName;
        }
    }
}
