using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Process.DataIn;
using DMS.Library.Services.Models.Process.DataOut;
using DMS.Shared.Commons;

namespace DMS.Library.Services.Interfaces
{
    public interface IProcessService
    {
        Task<Result<PaginationDataOut<ProcessDataOut>, ResponseError>> Query(string codePrefix, QueryProcessDataIn dataIn);
        Task<Result<ProcessStatisticsDataOut, ResponseError>> GetStatistics(string codePrefix);
        Task<Result<ProcessDetailsDataOut, ResponseError>> Get(string code);
        Task<Result<List<StepDetailsDataOut>, ResponseError>> GetTemplate(string codePrefix);
        // addLinked adds rows that belong to the new process (e.g. its bill) in the same transaction
        Task<Result<string, ResponseError>> Create(
            string codePrefix,
            CreateProcessDataIn dataIn,
            Func<ProcessEntity, Task<Result<bool, ResponseError>>>? addLinked = null);
        Task<Result<bool, ResponseError>> UploadStepDocument(UploadStepDocumentDataIn dataIn);
        Task<Result<bool, ResponseError>> DeleteStepDocument(Guid documentId);
        Task<Result<bool, ResponseError>> VerifyStep(Guid stepId);
        Task<Result<bool, ResponseError>> Complete(string code);
        Task<Result<bool, ResponseError>> Reopen(string code);
        Task<Result<bool, ResponseError>> Delete(string code);
    }
}
