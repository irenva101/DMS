using CSharpFunctionalExtensions;
using DMS.Library.Data;
using DMS.Library.Repositories.Interfaces;
using DMS.Library.Repositories.Models;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Repositories.Implementations
{
    public class StepRepository : Repository<StepEntity>, IStepRepository
    {
        public StepRepository(DmsContext context, ILogger<StepRepository> logger)
            : base(context, logger) { }

        // With its process, company, requirements and files, for status checks and storage keys
        public async Task<Result<StepEntity, ResponseError>> GetWithProcess(Guid id)
        {
            try
            {
                var stepFromDb = await _dbContext.Set<StepEntity>()
                    .Include(x => x.Process)
                        .ThenInclude(x => x.Company)
                    .Include(x => x.StepDefinition)
                        .ThenInclude(x => x.DocumentRequirements)
                    .Include(x => x.Documents.Where(d => !d.IsDeleted))
                    .AsSplitQuery()
                    .FirstOrDefaultAsync(x => !x.IsDeleted && x.DmsId == id && !x.Process.IsDeleted);

                if (stepFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given step doesn't exist in the system."
                    );
                }
                return stepFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }
    }
}
