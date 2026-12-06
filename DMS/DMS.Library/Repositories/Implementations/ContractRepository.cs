using CSharpFunctionalExtensions;
using DMS.Library.Data;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Interfaces;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Contract.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using DMS.Shared.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Repositories.Implementations
{
    public class ContractRepository : Repository<ContractEntity>, IContractRepository
    {
        public ContractRepository(DmsContext context, ILogger<ContractRepository> logger)
            : base(context, logger) { }

        public async Task<Result<PaginationDataOut<ContractEntity>, ResponseError>> QueryContracts(QueryContractDataIn dataIn, DateOnly today)
        {
            try
            {
                var query = GetContractsQuery();

                //search by title, code and company name
                if (!string.IsNullOrWhiteSpace(dataIn.Search))
                {
                    var search = dataIn.Search.Trim().ToUpper();
                    query = query.Where(x =>
                        x.Title.ToUpper().Contains(search)
                        || x.Code.ToUpper().Contains(search)
                        || x.Company.Name.ToUpper().Contains(search));
                }

                //filter by company
                if (dataIn.CompanyId != null)
                    query = query.Where(x => x.Company.DmsId == dataIn.CompanyId);

                //filter by status; same dates as ContractStatusRules.GetStatus
                var expiringUntil = today.AddDays(ContractStatusRules.ExpiringDays);
                query = dataIn.Status switch
                {
                    ContractStatus.OpenEnded => query.Where(x => x.ExpiryDate == null),
                    ContractStatus.Expired => query.Where(x => x.ExpiryDate < today),
                    ContractStatus.Expiring => query.Where(x => x.ExpiryDate >= today && x.ExpiryDate <= expiringUntil),
                    ContractStatus.Active => query.Where(x => x.ExpiryDate > expiringUntil),
                    _ => query,
                };

                //newest first
                query = query.OrderByDescending(x => x.Id);

                return new PaginationDataOut<ContractEntity>()
                {
                    Count = await query.CountAsync(),
                    Data = await query
                        .Include(x => x.Company)
                        .Include(x => x.Documents.Where(d => !d.IsDeleted))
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

        // For the statistics; the status is computed from these by ContractStatusRules
        public async Task<Result<List<DateOnly?>, ResponseError>> GetAllExpiryDates()
        {
            try
            {
                return await GetContractsQuery()
                    .Select(x => x.ExpiryDate)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<ContractEntity, ResponseError>> GetByCode(string code)
        {
            try
            {
                var contractFromDb = await GetContractsQuery()
                    .Include(x => x.Company)
                    .FirstOrDefaultAsync(x => x.Code == code);

                if (contractFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given contract doesn't exist in the system."
                    );
                }
                return contractFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        private IQueryable<ContractEntity> GetContractsQuery()
        {
            return _dbContext.Set<ContractEntity>().Where(x => !x.IsDeleted);
        }
    }
}
