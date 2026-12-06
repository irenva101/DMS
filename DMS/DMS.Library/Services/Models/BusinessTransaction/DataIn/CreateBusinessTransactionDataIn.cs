namespace DMS.Library.Services.Models.BusinessTransaction.DataIn
{
    public class CreateBusinessTransactionDataIn
    {
        // An existing company; when empty, CompanyName is used and the company is created if it doesn't exist
        public Guid? CompanyId { get; set; }
        public string? CompanyName { get; set; }
    }
}
