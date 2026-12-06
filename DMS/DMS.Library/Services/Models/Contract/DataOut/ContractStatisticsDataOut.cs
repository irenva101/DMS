namespace DMS.Library.Services.Models.Contract.DataOut
{
    // Counts over all contracts, not just one page
    public class ContractStatisticsDataOut
    {
        public int Active { get; set; }
        public int Expiring { get; set; }
        public int Expired { get; set; }
        public int OpenEnded { get; set; }
    }
}
