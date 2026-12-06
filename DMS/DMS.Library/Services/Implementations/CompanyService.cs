using CSharpFunctionalExtensions;
using DMS.Library.Repositories.UOWs;
using DMS.Library.Services.Interfaces;
using DMS.Shared.Commons;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Services.Implementations
{
    public class CompanyService(IUnitOfWork _unitOfWork, ILogger<CompanyService> _logger) : ICompanyService
    {
        public async Task<Result<List<DictionaryItem<Guid>>, ResponseError>> GetAllForOptions()
        {
            try
            {
                var companiesFromDb = await _unitOfWork.GetCompanyRepository().GetAllForOptions();
                if (companiesFromDb.IsFailure)
                    return companiesFromDb.Error;

                return companiesFromDb.Value
                    .Select(x => new DictionaryItem<Guid> { Name = x.Name, Value = x.DmsId })
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }
    }
}
