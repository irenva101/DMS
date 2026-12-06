using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Process.DataIn
{
    public class QueryProcessByCustomerTypeDataIn : QueryProcessDataIn
    {
        public CustomerType CustomerType { get; set; }
    }
}
