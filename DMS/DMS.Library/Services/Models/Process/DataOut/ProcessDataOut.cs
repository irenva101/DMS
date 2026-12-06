using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.Process.DataOut
{
    // One row of the list
    public class ProcessDataOut
    {
        public string Code { get; set; }
        public string CompanyName { get; set; }
        public ProcessStatus Status { get; set; }
        public int MissingDocuments { get; set; }
        public List<ProcessStepDataOut> Steps { get; set; } = [];

        public ProcessDataOut()
        {

        }

        // Expects Company and Steps with StepDefinition.DocumentRequirements and Documents loaded
        public ProcessDataOut(ProcessEntity x)
        {
            Code = x.Code;
            CompanyName = x.Company.Name;
            Status = ProcessStatusRules.GetStatus(x);
            MissingDocuments = x.Steps.Sum(ProcessStatusRules.CountMissing);
            Steps = x.Steps
                .OrderBy(s => s.StepDefinition.Order)
                .Select(s => new ProcessStepDataOut
                {
                    Name = s.StepDefinition.Name,
                    Status = ProcessStatusRules.GetStepStatus(s),
                })
                .ToList();
        }
    }

    public class ProcessStepDataOut
    {
        public string Name { get; set; }
        public StepStatus Status { get; set; }
    }
}
