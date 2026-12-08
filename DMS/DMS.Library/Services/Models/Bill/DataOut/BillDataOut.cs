using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Process.DataOut;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Bill.DataOut
{
    // One row of the list
    public class BillDataOut
    {
        public string Code { get; set; }
        public string CompanyName { get; set; }
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        public DateOnly IssueDate { get; set; }
        public DateOnly MaturityDate { get; set; }
        public BillMaturityStatus MaturityStatus { get; set; }
        public DateTime? LastUpdateTime { get; set; }
        // Of its "Tok menice" process
        public ProcessStatus Status { get; set; }
        public int MissingDocuments { get; set; }
        public List<ProcessStepDataOut> Steps { get; set; } = [];

        public BillDataOut()
        {

        }

        // Expects Company and Process with everything ProcessDataOut needs loaded
        public BillDataOut(BillEntity x, DateOnly today)
        {
            Code = x.Code;
            CompanyName = x.Company.Name;
            Amount = x.Amount;
            Currency = x.Currency;
            IssueDate = x.IssueDate;
            MaturityDate = x.MaturityDate;
            MaturityStatus = BillMaturityRules.GetStatus(x.MaturityDate, today);
            LastUpdateTime = x.LastUpdateTime;

            var process = new ProcessDataOut(x.Process!);
            Status = process.Status;
            MissingDocuments = process.MissingDocuments;
            Steps = process.Steps;
        }
    }
}
