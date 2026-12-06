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
    public class CompanyRepository : Repository<CompanyEntity>, ICompanyRepository
    {
        public CompanyRepository(DmsContext context, ILogger<CompanyRepository> logger)
            : base(context, logger) { }

        public async Task<Result<List<CompanyEntity>, ResponseError>> GetAllForOptions()
        {
            try
            {
                return await _dbContext.Set<CompanyEntity>()
                    .Where(x => !x.IsDeleted)
                    .OrderBy(x => x.Name)
                    .AsNoTracking()
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // Case-insensitive, so "metalprom" reuses "Metalprom d.o.o." only on an exact name match
        public async Task<Result<CompanyEntity, ResponseError>> GetByName(string name)
        {
            try
            {
                var companyFromDb = await _dbContext.Set<CompanyEntity>()
                    .FirstOrDefaultAsync(x => !x.IsDeleted && x.Name.ToUpper() == name.ToUpper());

                if (companyFromDb == null)
                {
                    return new ResponseError(
                        ResponseErrorCode.Database_NotFound,
                        "The given company doesn't exist in the system."
                    );
                }
                return companyFromDb;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "{ErrorMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // By id; else by name; else a new company that is saved together with whatever refers to it
        public async Task<Result<CompanyEntity, ResponseError>> GetOrNew(Guid? companyId, string? companyName, string? countryCode)
        {
            if (companyId != null)
                return await GetByDmsIdAsync(companyId);

            var name = companyName!.Trim();
            var existing = await GetByName(name);
            if (existing.IsSuccess)
                return existing.Value;
            if (existing.Error.ErrorCode != ResponseErrorCode.Database_NotFound)
                return existing.Error;

            return new CompanyEntity { Name = name, CountryCode = countryCode?.ToUpperInvariant() ?? "RS" };
        }
    }
}
