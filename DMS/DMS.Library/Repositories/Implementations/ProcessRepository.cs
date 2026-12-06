using CSharpFunctionalExtensions;
using DMS.Library.Data;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Interfaces;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using DMS.Shared.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Repositories.Implementations
{
    public class ProcessRepository : Repository<ProcessEntity>, IProcessRepository
    {
        public ProcessRepository(DmsContext context, ILogger<ProcessRepository> logger)
            : base(context, logger) { }

        public async Task<Result<PaginationDataOut<ProcessEntity>, ResponseError>> QueryBusinessTransactions(QueryBusinessTransactionDataIn dataIn)
        {
            try
            {
                var query = GetBusinessTransactionsQuery();

                //search by company name and code
                if (!string.IsNullOrWhiteSpace(dataIn.Search))
                {
                    var search = dataIn.Search.Trim().ToUpper();
                    query = query.Where(x => x.Company.Name.ToUpper().Contains(search) || x.Code.ToUpper().Contains(search));
                }

                //filter by company
                if (dataIn.CompanyId != null)
                    query = query.Where(x => x.Company.DmsId == dataIn.CompanyId);

                //filter by status; same rules as ProcessStatusRules.GetStatus
                query = dataIn.Status switch
                {
                    BusinessTransactionStatus.Completed => query.Where(x => x.IsCompleted),
                    BusinessTransactionStatus.MissingDocuments => query.Where(x =>
                        !x.IsCompleted && x.Steps.AsQueryable().Sum(ProcessStatusRules.MissingDocuments) > 0),
                    BusinessTransactionStatus.PendingVerification => query.Where(x =>
                        !x.IsCompleted && x.Steps.AsQueryable().Sum(ProcessStatusRules.MissingDocuments) == 0
                        && x.Steps.Any(s => !s.IsVerified)),
                    BusinessTransactionStatus.AwaitingCompletion => query.Where(x =>
                        !x.IsCompleted && x.Steps.AsQueryable().Sum(ProcessStatusRules.MissingDocuments) == 0
                        && x.Steps.All(s => s.IsVerified)),
                    _ => query,
                };

                //newest first
                query = query.OrderByDescending(x => x.Id);

                return new PaginationDataOut<ProcessEntity>()
                {
                    Count = await query.CountAsync(),
                    Data = await WithDetails(query)
                        .Skip((dataIn.PageInfo.Page - 1) * dataIn.PageInfo.PageSize)
                        .Take(dataIn.PageInfo.PageSize)
                        .AsNoTracking()
                        .ToListAsync(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<Dictionary<BusinessTransactionStatus, int>, ResponseError>> GetBusinessTransactionStatusCounts()
        {
            try
            {
                var rows = await GetBusinessTransactionsQuery()
                    .Select(x => new
                    {
                        x.IsCompleted,
                        MissingDocuments = x.Steps.AsQueryable().Sum(ProcessStatusRules.MissingDocuments),
                        UnverifiedSteps = x.Steps.Count(s => !s.IsVerified),
                    })
                    .ToListAsync();

                return rows
                    .GroupBy(x => ProcessStatusRules.GetStatus(x.IsCompleted, x.MissingDocuments, x.UnverifiedSteps))
                    .ToDictionary(g => g.Key, g => g.Count());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<ProcessEntity, ResponseError>> GetBusinessTransactionByCode(string code, bool asNoTracking = false)
        {
            try
            {
                var query = WithDetails(GetBusinessTransactionsQuery().Where(x => x.Code == code));

                if (asNoTracking)
                    query = query.AsNoTracking();

                var processFromDb = await query.FirstOrDefaultAsync();
                if (processFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given business transaction doesn't exist in the system."
                    );
                }
                return processFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        private IQueryable<ProcessEntity> GetBusinessTransactionsQuery()
        {
            return _dbContext.Set<ProcessEntity>()
                .Where(x => !x.IsDeleted && x.ProcessType.Module == ProcessModule.BusinessTransaction);
        }

        // Everything ProcessStatusRules and the DataOuts need
        private static IQueryable<ProcessEntity> WithDetails(IQueryable<ProcessEntity> query)
        {
            return query
                .Include(x => x.Company)
                .Include(x => x.Steps)
                    .ThenInclude(x => x.StepDefinition)
                        .ThenInclude(x => x.DocumentRequirements)
                .Include(x => x.Steps)
                    .ThenInclude(x => x.Documents.Where(d => !d.IsDeleted))
                .AsSplitQuery();
        }
    }
}
