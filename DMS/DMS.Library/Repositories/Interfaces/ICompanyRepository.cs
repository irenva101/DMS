using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface ICompanyRepository : IRepository<CompanyEntity>
    {
        Task<Result<List<CompanyEntity>, ResponseError>> GetAllForOptions();
        Task<Result<CompanyEntity, ResponseError>> GetByName(string name);
        Task<Result<CompanyEntity, ResponseError>> GetOrNew(Guid? companyId, string? companyName, string? countryCode);
    }
}
