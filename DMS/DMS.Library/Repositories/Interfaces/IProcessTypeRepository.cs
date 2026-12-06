using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IProcessTypeRepository : IRepository<ProcessTypeEntity>
    {
        Task<Result<ProcessTypeEntity, ResponseError>> GetActiveByModule(ProcessModule module);
    }
}
