using CSharpFunctionalExtensions;
using DMS.Library.Services.Models.Bill.DataIn;
using DMS.Library.Services.Models.Bill.DataOut;
using DMS.Shared.Commons;

namespace DMS.Library.Services.Interfaces
{
    public interface IBillService
    {
        Task<Result<PaginationDataOut<BillDataOut>, ResponseError>> Query(QueryBillDataIn dataIn);
        Task<Result<BillDataOut, ResponseError>> Get(string code);
        Task<Result<string, ResponseError>> Create(CreateBillDataIn dataIn);
    }
}
