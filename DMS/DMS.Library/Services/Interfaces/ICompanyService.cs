using CSharpFunctionalExtensions;
using DMS.Shared.Commons;

namespace DMS.Library.Services.Interfaces
{
    public interface ICompanyService
    {
        Task<Result<List<DictionaryItem<Guid>>, ResponseError>> GetAllForOptions();
    }
}
