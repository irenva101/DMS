using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IStepRepository : IRepository<StepEntity>
    {
        Task<Result<StepEntity, ResponseError>> GetWithProcess(Guid id);
    }
}
