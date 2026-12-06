using DMS.Library.Repositories.Models;
using DMS.Shared.Constants;
using System.Linq.Expressions;

namespace DMS.Library.Helpers
{
    /// <summary>
    /// The one place that decides step and process statuses. The expression runs in SQL for filters and
    /// statistics, and compiled in memory for loaded entities, so both always agree.
    /// </summary>
    public static class ProcessStatusRules
    {
        // Required documents of the step without a file; a step without requirements needs at least one file
        public static readonly Expression<Func<StepEntity, int>> MissingDocuments = s =>
            s.StepDefinition.DocumentRequirements.Any(r => r.IsRequired)
                ? s.StepDefinition.DocumentRequirements.Count(r =>
                    r.IsRequired && !s.Documents.Any(d => !d.IsDeleted && d.RequirementId == r.Id))
                : s.Documents.Any(d => !d.IsDeleted) ? 0 : 1;

        private static readonly Func<StepEntity, int> MissingDocumentsCompiled = MissingDocuments.Compile();

        // Expects StepDefinition.DocumentRequirements and Documents loaded
        public static int CountMissing(StepEntity step) => MissingDocumentsCompiled(step);

        public static StepStatus GetStepStatus(StepEntity step)
        {
            if (step.IsVerified)
                return StepStatus.Verified;

            return CountMissing(step) > 0 ? StepStatus.Missing : StepStatus.Submitted;
        }

        public static BusinessTransactionStatus GetStatus(bool isCompleted, int missingDocuments, int unverifiedSteps)
        {
            if (isCompleted)
                return BusinessTransactionStatus.Completed;
            if (missingDocuments > 0)
                return BusinessTransactionStatus.MissingDocuments;
            if (unverifiedSteps > 0)
                return BusinessTransactionStatus.PendingVerification;

            return BusinessTransactionStatus.AwaitingCompletion;
        }

        // Expects Steps with StepDefinition.DocumentRequirements and Documents loaded
        public static BusinessTransactionStatus GetStatus(ProcessEntity process) =>
            GetStatus(
                process.IsCompleted,
                process.Steps.Sum(CountMissing),
                process.Steps.Count(s => !s.IsVerified));
    }
}
