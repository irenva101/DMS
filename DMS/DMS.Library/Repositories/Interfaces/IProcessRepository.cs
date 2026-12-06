using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Process.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IProcessRepository : IRepository<ProcessEntity>
    {
        Task<Result<PaginationDataOut<ProcessEntity>, ResponseError>> QueryProcesses(string codePrefix, QueryProcessDataIn dataIn);
        Task<Result<Dictionary<ProcessStatus, int>, ResponseError>> GetStatusCounts(string codePrefix);
        Task<Result<ProcessEntity, ResponseError>> GetByCode(string code, bool asNoTracking = false);
    }
}
