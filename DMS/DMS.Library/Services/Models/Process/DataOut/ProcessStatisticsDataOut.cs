namespace DMS.Library.Services.Models.Process.DataOut
{
    // Counts over all processes of one template, not just one page
    public class ProcessStatisticsDataOut
    {
        public int MissingDocuments { get; set; }
        public int PendingVerification { get; set; }
        public int AwaitingCompletion { get; set; }
        public int Completed { get; set; }
    }
}
