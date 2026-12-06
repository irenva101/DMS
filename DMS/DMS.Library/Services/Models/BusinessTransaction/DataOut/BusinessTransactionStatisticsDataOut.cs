namespace DMS.Library.Services.Models.BusinessTransaction.DataOut
{
    // Counts over all business transactions, not just one page
    public class BusinessTransactionStatisticsDataOut
    {
        public int MissingDocuments { get; set; }
        public int PendingVerification { get; set; }
        public int AwaitingCompletion { get; set; }
        public int Completed { get; set; }
    }
}
