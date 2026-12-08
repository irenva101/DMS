using CSharpFunctionalExtensions;
using DMS.Library.Constants;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Library.Repositories.UOWs;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Bill.DataIn;
using DMS.Library.Services.Models.Bill.DataOut;
using DMS.Shared.Commons;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Services.Implementations
{
    public class BillService(
        IUnitOfWork _unitOfWork,
        IProcessService _processService,
        ILogger<BillService> _logger
        ) : IBillService
    {
        public async Task<Result<PaginationDataOut<BillDataOut>, ResponseError>> Query(QueryBillDataIn dataIn)
        {
            try
            {
                var billsFromDb = await _unitOfWork.GetBillRepository().QueryBills(dataIn);
                if (billsFromDb.IsFailure)
                    return billsFromDb.Error;

                var today = ContractStatusRules.Today();
                return new PaginationDataOut<BillDataOut>
                {
                    Count = billsFromDb.Value.Count,
                    Data = billsFromDb.Value.Data.Select(x => new BillDataOut(x, today)).ToList(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<BillDataOut, ResponseError>> Get(string code)
        {
            try
            {
                var billFromDb = await _unitOfWork.GetBillRepository().GetByCode(code);
                if (billFromDb.IsFailure)
                    return billFromDb.Error;

                return new BillDataOut(billFromDb.Value, ContractStatusRules.Today());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // The bill gets the code of its process (MNC-2026-0001, ...)
        public async Task<Result<string, ResponseError>> Create(CreateBillDataIn dataIn)
        {
            try
            {
                return await _processService.Create(ProcessCodePrefix.Bill, dataIn, async process =>
                {
                    var added = await _unitOfWork.GetBillRepository().AddAsync(new BillEntity
                    {
                        Code = process.Code,
                        Amount = dataIn.Amount,
                        Currency = dataIn.Currency,
                        IssueDate = DateOnly.FromDateTime(dataIn.IssueDate),
                        MaturityDate = DateOnly.FromDateTime(dataIn.MaturityDate),
                        Company = process.Company,
                        Process = process,
                        LastUpdateTime = DateTime.UtcNow,
                    });
                    if (added.IsFailure)
                        return added.Error;

                    return true;
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }
    }
}
