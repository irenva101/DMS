using CSharpFunctionalExtensions;
using DMS.Library.Data;
using DMS.Library.Repositories.Interfaces;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.FormTemplate.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Repositories.Implementations
{
    public class FormTemplateRepository : Repository<FormTemplateEntity>, IFormTemplateRepository
    {
        public FormTemplateRepository(DmsContext context, ILogger<FormTemplateRepository> logger)
            : base(context, logger) { }

        public async Task<Result<PaginationDataOut<FormTemplateEntity>, ResponseError>> Query(QueryFormDataIn dataIn)
        {
            try
            {
                var query = GetPagingQuery().AsNoTracking();

                //search by name
                if (!string.IsNullOrWhiteSpace(dataIn.Search))
                    query = query.Where(x => x.Name.ToUpper().Contains(dataIn.Search.Trim().ToUpper()));

                //filter by category
                if (!string.IsNullOrWhiteSpace(dataIn.Category))
                    query = query.Where(x => x.Category == dataIn.Category.Trim());

                //sorting by LastUpdateTime; forms without one (created before it was set) go last in both directions
                if (dataIn.Sorting == SortingType.Ascending)
                    query = query.OrderBy(x => x.LastUpdateTime == null).ThenBy(x => x.LastUpdateTime).ThenBy(x => x.Id);
                else
                    query = query.OrderBy(x => x.LastUpdateTime == null).ThenByDescending(x => x.LastUpdateTime).ThenBy(x => x.Id);

                return new PaginationDataOut<FormTemplateEntity>()
                {
                    Count = await query.CountAsync(),
                    Data = await query
                        .Skip((dataIn.Page - 1) * dataIn.PageSize)
                        .Take(dataIn.PageSize)
                        .ToListAsync(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        private IQueryable<FormTemplateEntity> GetPagingQuery()
        {
            return _dbContext.Set<FormTemplateEntity>()
                .Include(x => x.Documents.Where(d => !d.IsDeleted))
                .Where(x => !x.IsDeleted);
        }

        public async Task<Result<List<string>, ResponseError>> GetCategories()
        {
            try
            {
                return await _dbContext.Set<FormTemplateEntity>()
                    .Where(f => !f.IsDeleted)
                    .Select(f => f.Category)
                    .Distinct()
                    .OrderBy(c => c)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }
    }
}
