using CSharpFunctionalExtensions;
using DMS.Library.Data;
using DMS.Library.Repositories.Interfaces;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Bill.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Repositories.Implementations
{
    public class BillRepository : Repository<BillEntity>, IBillRepository
    {
        public BillRepository(DmsContext context, ILogger<BillRepository> logger)
            : base(context, logger) { }

        public async Task<Result<PaginationDataOut<BillEntity>, ResponseError>> QueryBills(QueryBillDataIn dataIn)
        {
            try
            {
                var query = GetBillsQuery();

                //search by code
                if (!string.IsNullOrWhiteSpace(dataIn.Search))
                {
                    var search = dataIn.Search.Trim().ToUpper();
                    query = query.Where(x => x.Code.ToUpper().Contains(search));
                }

                //filter by company
                if (dataIn.CompanyId != null)
                    query = query.Where(x => x.Company.DmsId == dataIn.CompanyId);

                //sorting by LastUpdateTime; bills without one go last in both directions
                if (dataIn.Sorting == SortingType.Ascending)
                    query = query.OrderBy(x => x.LastUpdateTime == null).ThenBy(x => x.LastUpdateTime).ThenBy(x => x.Id);
                else
                    query = query.OrderBy(x => x.LastUpdateTime == null).ThenByDescending(x => x.LastUpdateTime).ThenBy(x => x.Id);

                return new PaginationDataOut<BillEntity>()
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

        public async Task<Result<BillEntity, ResponseError>> GetByCode(string code)
        {
            try
            {
                var billFromDb = await WithDetails(GetBillsQuery().Where(x => x.Code == code))
                    .AsNoTracking()
                    .FirstOrDefaultAsync();

                if (billFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given bill doesn't exist in the system."
                    );
                }
                return billFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // Only bills whose process still exists; every bill is created with one
        private IQueryable<BillEntity> GetBillsQuery()
        {
            return _dbContext.Set<BillEntity>().Where(x => !x.IsDeleted && x.Process != null && !x.Process.IsDeleted);
        }

        // Everything BillDataOut needs
        private static IQueryable<BillEntity> WithDetails(IQueryable<BillEntity> query)
        {
            return query
                .Include(x => x.Company)
                .Include(x => x.Process!.Company)
                .Include(x => x.Process!.Steps)
                    .ThenInclude(x => x.StepDefinition)
                        .ThenInclude(x => x.DocumentRequirements)
                .Include(x => x.Process!.Steps)
                    .ThenInclude(x => x.Documents.Where(d => !d.IsDeleted))
                .AsSplitQuery();
        }
    }
}
