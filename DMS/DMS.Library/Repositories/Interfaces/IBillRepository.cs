using CSharpFunctionalExtensions;
using DMS.Library.Repositories.Models;
using DMS.Library.Services.Models.Bill.DataIn;
using DMS.Shared.Commons;
using DMS.Shared.Repositories;

namespace DMS.Library.Repositories.Interfaces
{
    public interface IBillRepository : IRepository<BillEntity>
    {
        Task<Result<PaginationDataOut<BillEntity>, ResponseError>> QueryBills(QueryBillDataIn dataIn);
        Task<Result<BillEntity, ResponseError>> GetByCode(string code);
    }
}
