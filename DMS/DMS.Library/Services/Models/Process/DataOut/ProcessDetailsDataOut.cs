using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Process.DataOut
{
    public class ProcessDetailsDataOut
    {
        public string Code { get; set; }
        public string CompanyName { get; set; }
        public ProcessStatus Status { get; set; }
        public int MissingDocuments { get; set; }
        public bool IsCompleted { get; set; }
        public List<StepDetailsDataOut> Steps { get; set; } = [];

        public ProcessDetailsDataOut()
        {

        }

        // Expects Company and Steps with StepDefinition.DocumentRequirements and non-deleted Documents loaded
        public ProcessDetailsDataOut(ProcessEntity x)
        {
            Code = x.Code;
            CompanyName = x.Company.Name;
            Status = ProcessStatusRules.GetStatus(x);
            MissingDocuments = x.Steps.Sum(ProcessStatusRules.CountMissing);
            IsCompleted = x.IsCompleted;
            Steps = x.Steps
                .OrderBy(s => s.StepDefinition.Order)
                .Select(s => new StepDetailsDataOut(s))
                .ToList();
        }
    }

    public class StepDetailsDataOut
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public string? Description { get; set; }
        public int Order { get; set; }
        public StepStatus Status { get; set; }
        public List<StepRequirementDataOut> Requirements { get; set; } = [];
        // Files not tied to a requested document
        public List<StepDocumentDataOut> ExtraDocuments { get; set; } = [];

        public StepDetailsDataOut()
        {

        }

        public StepDetailsDataOut(StepEntity x)
        {
            var documents = x.Documents.Where(d => !d.IsDeleted).ToList();

            Id = x.DmsId;
            Name = x.StepDefinition.Name;
            Description = x.StepDefinition.Description;
            Order = x.StepDefinition.Order;
            Status = ProcessStatusRules.GetStepStatus(x);
            Requirements = x.StepDefinition.DocumentRequirements
                .OrderBy(r => r.SortOrder)
                .Select(r => new StepRequirementDataOut
                {
                    Id = r.DmsId,
                    Name = r.Name,
                    IsRequired = r.IsRequired,
                    Documents = documents
                        .Where(d => d.RequirementId == r.Id)
                        .Select(d => new StepDocumentDataOut(d))
                        .ToList(),
                })
                .ToList();
            ExtraDocuments = documents
                .Where(d => d.RequirementId == null)
                .Select(d => new StepDocumentDataOut(d))
                .ToList();
        }

        // A step of the template, before the process exists (draft); Id is the step definition's id
        public StepDetailsDataOut(StepDefinitionEntity x)
        {
            Id = x.DmsId;
            Name = x.Name;
            Description = x.Description;
            Order = x.Order;
            Status = StepStatus.Missing;
            Requirements = x.DocumentRequirements
                .OrderBy(r => r.SortOrder)
                .Select(r => new StepRequirementDataOut
                {
                    Id = r.DmsId,
                    Name = r.Name,
                    IsRequired = r.IsRequired,
                })
                .ToList();
        }
    }

    public class StepRequirementDataOut
    {
        public Guid Id { get; set; }
        public string Name { get; set; }
        public bool IsRequired { get; set; }
        public List<StepDocumentDataOut> Documents { get; set; } = [];
    }

    public class StepDocumentDataOut
    {
        // For api/documents/{id}/download
        public Guid Id { get; set; }
        public string FileName { get; set; }
        public long SizeBytes { get; set; }

        public StepDocumentDataOut()
        {

        }

        public StepDocumentDataOut(DocumentEntity x)
        {
            Id = x.DmsId;
            FileName = x.OriginalFileName;
            SizeBytes = x.SizeBytes;
        }
    }
}
