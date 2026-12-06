using Microsoft.AspNetCore.Http;

namespace DMS.Library.Services.Models.Process.DataIn
{
    public class CreateProcessDataIn
    {
        // An existing company; when empty, CompanyName is used and the company is created if it doesn't exist
        public Guid? CompanyId { get; set; }
        public string? CompanyName { get; set; }
        // ISO 3166-1 alpha-2 of a new company; "RS" when empty
        public string? CountryCode { get; set; }

        // A process is saved only together with its first file
        // Step of the template (StepDetailsDataOut.Id of the draft) the file belongs to
        public Guid StepDefinitionId { get; set; }
        // Which requested document the file fulfills; empty for an extra attachment
        public Guid? RequirementId { get; set; }
        public IFormFile File { get; set; }
    }
}
