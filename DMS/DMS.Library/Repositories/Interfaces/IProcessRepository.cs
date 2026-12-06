using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IProcessRepository : IRepository<ProcessEntity>
    {
        Task<Result<PaginationDataOut<ProcessEntity>, ResponseError>> QueryBusinessTransactions(QueryBusinessTransactionDataIn dataIn);
        Task<Result<Dictionary<BusinessTransactionStatus, int>, ResponseError>> GetBusinessTransactionStatusCounts();
        Task<Result<ProcessEntity, ResponseError>> GetBusinessTransactionByCode(string code, bool asNoTracking = false);
    }
}
