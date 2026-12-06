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
    public class ProcessTypeRepository : Repository<ProcessTypeEntity>, IProcessTypeRepository
    {
        public ProcessTypeRepository(DmsContext context, ILogger<ProcessTypeRepository> logger)
            : base(context, logger) { }

        // The template new processes with this code prefix are created from, with its steps in order and their requested documents
        public async Task<Result<ProcessTypeEntity, ResponseError>> GetActiveByCodePrefix(string codePrefix)
        {
            try
            {
                var processTypeFromDb = await _dbContext.Set<ProcessTypeEntity>()
                    .Include(x => x.StepDefinitions.Where(d => !d.IsDeleted).OrderBy(d => d.Order))
                        .ThenInclude(x => x.DocumentRequirements)
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x => !x.IsDeleted && x.IsActive && x.CodePrefix == codePrefix);

                if (processTypeFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "There is no active process template with this code prefix."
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
