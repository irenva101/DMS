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
    public class DocumentRepository : Repository<DocumentEntity>, IDocumentRepository
    {
        public DocumentRepository(DmsContext context, ILogger<DocumentRepository> logger)
            : base(context, logger) { }

        // A file attached to a step, with the step and its process
        public async Task<Result<DocumentEntity, ResponseError>> GetStepDocument(Guid id)
        {
            try
            {
                var documentFromDb = await _dbContext.Set<DocumentEntity>()
                    .Include(x => x.Step!)
                        .ThenInclude(x => x.Process)
                    .Include(x => x.Step!)
                        .ThenInclude(x => x.StepDefinition)
                    .FirstOrDefaultAsync(x => !x.IsDeleted && x.DmsId == id && x.StepId != null);

                if (documentFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given document doesn't exist in the system."
                    );
                }
                return documentFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // A document that is not deleted and whose owner (process, contract, bill or form) is not deleted either
        public async Task<Result<DocumentEntity, ResponseError>> GetDownloadable(Guid id)
        {
            try
            {
                var documentFromDb = await _dbContext.Set<DocumentEntity>()
                    .AsNoTracking()
                    .FirstOrDefaultAsync(x =>
                        x.DmsId == id
                        && !x.IsDeleted
                        && (x.StepId == null || (!x.Step!.IsDeleted && !x.Step.Process.IsDeleted))
                        && (x.ContractId == null || !x.Contract!.IsDeleted)
                        && (x.BillId == null || !x.Bill!.IsDeleted)
                        && (x.FormTemplateId == null || !x.FormTemplate!.IsDeleted));

                if (documentFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given document doesn't exist in the system."
                    );
                }
                return documentFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }
    }
}
