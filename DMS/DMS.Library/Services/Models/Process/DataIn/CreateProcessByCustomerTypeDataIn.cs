using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Process.DataIn
{
    public class CreateProcessByCustomerTypeDataIn : CreateProcessDataIn
    {
        public CustomerType CustomerType { get; set; }
    }
}
