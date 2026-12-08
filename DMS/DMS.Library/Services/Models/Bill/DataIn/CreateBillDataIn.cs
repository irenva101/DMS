using DMS.Library.Services.Models.Process.DataIn;

namespace DMS.Library.Services.Models.Bill.DataIn
{
    // A bill is saved together with its "Tok menice" process and the process's first file
    public class CreateBillDataIn : CreateProcessDataIn
    {
        public decimal Amount { get; set; }
        public string Currency { get; set; }
        // DateTime, not DateOnly: the generated client sends form dates as ISO date-times; only the date is kept
        public DateTime IssueDate { get; set; }
        public DateTime MaturityDate { get; set; }
    }
}
