using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Shared.Constants;

namespace DMS.Library.Services.Models.BusinessTransaction.DataOut
{
    // One row of the list
    public class BusinessTransactionDataOut
    {
        public string Code { get; set; }
        public string CompanyName { get; set; }
        public BusinessTransactionStatus Status { get; set; }
        public int MissingDocuments { get; set; }
        public List<BusinessTransactionStepDataOut> Steps { get; set; } = [];

        public BusinessTransactionDataOut()
        {

        }

        // Expects Company and Steps with StepDefinition.DocumentRequirements and Documents loaded
        public BusinessTransactionDataOut(ProcessEntity x)
        {
            Code = x.Code;
            CompanyName = x.Company.Name;
            Status = ProcessStatusRules.GetStatus(x);
            MissingDocuments = x.Steps.Sum(ProcessStatusRules.CountMissing);
            Steps = x.Steps
                .OrderBy(s => s.StepDefinition.Order)
                .Select(s => new BusinessTransactionStepDataOut
                {
                    Name = s.StepDefinition.Name,
                    Status = ProcessStatusRules.GetStepStatus(s),
                })
                .ToList();
        }
    }

    public class BusinessTransactionStepDataOut
    {
        public string Name { get; set; }
        public StepStatus Status { get; set; }
    }
}
