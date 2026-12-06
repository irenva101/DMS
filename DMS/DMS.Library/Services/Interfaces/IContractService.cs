using CSharpFunctionalExtensions;
using DMS.Library.Services.Models.Contract.DataIn;
using DMS.Library.Services.Models.Contract.DataOut;
using DMS.Shared.Commons;

namespace DMS.Library.Services.Interfaces
{
    public interface IContractService
    {
        Task<Result<PaginationDataOut<ContractDataOut>, ResponseError>> Query(QueryContractDataIn dataIn);
        Task<Result<ContractStatisticsDataOut, ResponseError>> GetStatistics();
        Task<Result<string, ResponseError>> Create(CreateContractDataIn dataIn);
        Task<Result<bool, ResponseError>> Delete(string code);
    }
}
