using CSharpFunctionalExtensions;
using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using DMS.Library.Services.Models.BusinessTransaction.DataOut;
using DMS.Shared.Commons;

namespace DMS.Library.Services.Interfaces
{
    public interface IBusinessTransactionService
    {
        Task<Result<PaginationDataOut<BusinessTransactionDataOut>, ResponseError>> Query(QueryBusinessTransactionDataIn dataIn);
        Task<Result<BusinessTransactionStatisticsDataOut, ResponseError>> GetStatistics();
        Task<Result<BusinessTransactionDetailsDataOut, ResponseError>> Get(string code);
        Task<Result<string, ResponseError>> Create(CreateBusinessTransactionDataIn dataIn);
        Task<Result<bool, ResponseError>> UploadStepDocument(UploadStepDocumentDataIn dataIn);
        Task<Result<bool, ResponseError>> DeleteStepDocument(Guid documentId);
        Task<Result<bool, ResponseError>> VerifyStep(Guid stepId);
        Task<Result<bool, ResponseError>> Complete(string code);
        Task<Result<bool, ResponseError>> Reopen(string code);
    }
}
