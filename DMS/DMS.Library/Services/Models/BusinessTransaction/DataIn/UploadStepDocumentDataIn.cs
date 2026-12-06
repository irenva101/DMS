using Microsoft.AspNetCore.Http;

namespace DMS.Library.Services.Models.BusinessTransaction.DataIn
{
    public class UploadStepDocumentDataIn
    {
        public Guid StepId { get; set; }
        // Which requested document the file fulfills; empty for an extra attachment
        public Guid? RequirementId { get; set; }
        public IFormFile File { get; set; }
    }
}
