using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.FormTemplate.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IFormTemplateRepository : IRepository<FormTemplateEntity>
    {
        Task<Result<PaginationDataOut<FormTemplateEntity>, ResponseError>> Query(QueryFormDataIn dataIn);
        Task<Result<List<string>, ResponseError>> GetCategories();
    }
}
