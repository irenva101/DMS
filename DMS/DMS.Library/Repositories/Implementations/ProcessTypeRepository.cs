using CSharpFunctionalExtensions;
using DMS.Library.Data;
using DMS.Library.Repositories.Interfaces;
using DMS.Library.Repositories.Models;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using DMS.Shared.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Repositories.Implementations
{
    public class ProcessTypeRepository : Repository<ProcessTypeEntity>, IProcessTypeRepository
    {
        public ProcessTypeRepository(DmsContext context, ILogger<ProcessTypeRepository> logger)
            : base(context, logger) { }

        // The template new processes of a module are created from, with its steps in order
        public async Task<Result<ProcessTypeEntity, ResponseError>> GetActiveByModule(ProcessModule module)
        {
            try
            {
                var processTypeFromDb = await _dbContext.Set<ProcessTypeEntity>()
                    .Include(x => x.StepDefinitions.Where(d => !d.IsDeleted).OrderBy(d => d.Order))
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => !x.IsDeleted && x.IsActive && x.Module == module);

                if (processTypeFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "There is no active process template for this module."
                    );
                }
                return processTypeFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }
    }
}
