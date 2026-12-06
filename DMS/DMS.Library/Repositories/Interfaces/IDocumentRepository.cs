using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IDocumentRepository : IRepository<DocumentEntity>
    {
        Task<Result<DocumentEntity, ResponseError>> GetStepDocument(Guid id);
        Task<Result<DocumentEntity, ResponseError>> GetDownloadable(Guid id);
    }
}
