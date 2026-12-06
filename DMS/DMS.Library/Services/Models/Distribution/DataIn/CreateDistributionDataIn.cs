using DMS.Library.Services.Models.Process.DataIn;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Distribution.DataIn
{
    public class CreateDistributionDataIn : CreateProcessDataIn
    {
        public CustomerType CustomerType { get; set; }
    }
}
