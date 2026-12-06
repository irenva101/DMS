using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Contract.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IContractRepository : IRepository<ContractEntity>
    {
        Task<Result<PaginationDataOut<ContractEntity>, ResponseError>> QueryContracts(QueryContractDataIn dataIn, DateOnly today);
        Task<Result<List<DateOnly?>, ResponseError>> GetAllExpiryDates();
        Task<Result<ContractEntity, ResponseError>> GetByCode(string code);
    }
}
