using CSharpFunctionalExtensions;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Library.Repositories.UOWs;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Contract.DataIn;
using DMS.Library.Services.Models.Contract.DataOut;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Services.Implementations
{
    public class ContractService(
        IUnitOfWork _unitOfWork,
        IFileStorage _fileStorage,
        ILogger<ContractService> _logger,
        IHttpContextAccessor _httpContextAccessor
        ) : IContractService
    {
        private const string CodePrefix = "CTR";

        // The signed-in user, from the "id" claim of the token; every endpoint that writes the audit log requires login
        private Guid UserId => Guid.Parse(_httpContextAccessor.HttpContext!.User.FindFirst("id")!.Value);

        public async Task<Result<PaginationDataOut<ContractDataOut>, ResponseError>> Query(QueryContractDataIn dataIn)
        {
            try
            {
                var today = ContractStatusRules.Today();
                var contractsFromDb = await _unitOfWork.GetContractRepository().QueryContracts(dataIn, today);
                if (contractsFromDb.IsFailure)
                    return contractsFromDb.Error;

                return new PaginationDataOut<ContractDataOut>
                {
                    Count = contractsFromDb.Value.Count,
                    Data = contractsFromDb.Value.Data.Select(x => new ContractDataOut(x, today)).ToList(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<ContractStatisticsDataOut, ResponseError>> GetStatistics()
        {
            try
            {
                var datesFromDb = await _unitOfWork.GetContractRepository().GetAllExpiryDates();
                if (datesFromDb.IsFailure)
                    return datesFromDb.Error;

                var today = ContractStatusRules.Today();
                var counts = datesFromDb.Value
                    .GroupBy(x => ContractStatusRules.GetStatus(x, today))
                    .ToDictionary(g => g.Key, g => g.Count());

                return new ContractStatisticsDataOut
                {
                    Active = counts.GetValueOrDefault(ContractStatus.Active),
                    Expiring = counts.GetValueOrDefault(ContractStatus.Expiring),
                    Expired = counts.GetValueOrDefault(ContractStatus.Expired),
                    OpenEnded = counts.GetValueOrDefault(ContractStatus.OpenEnded),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<string, ResponseError>> Create(CreateContractDataIn dataIn)
        {
            try
            {
                var company = await _unitOfWork.GetCompanyRepository().GetOrNew(dataIn.CompanyId, dataIn.CompanyName, countryCode: null);
                if (company.IsFailure)
                    return company.Error;

                return await _unitOfWork.CreateResilientTransaction().ExecuteAsync<Result<string, ResponseError>>(async () =>
                {
                    var year = DateTime.UtcNow.Year;
                    var sequence = await _unitOfWork.GetCodeSequenceRepository().GetNextValue(CodePrefix, year);
                    if (sequence.IsFailure)
                        return sequence.Error;

                    var code = $"{CodePrefix}-{year}-{sequence.Value:0000}";
                    var storageKey = $"Ugovori/{code}_{StorageKey.Sanitize(company.Value.Name)}/{StorageKey.FileName(dataIn.File.FileName)}";

                    var contract = new ContractEntity
                    {
                        Code = code,
                        Title = dataIn.Title.Trim(),
                        SignedDate = DateOnly.FromDateTime(dataIn.SignedDate),
                        ExpiryDate = dataIn.ExpiryDate == null ? null : DateOnly.FromDateTime(dataIn.ExpiryDate.Value),
                        Value = dataIn.Value,
                        Currency = dataIn.Currency,
                        Company = company.Value,
                        LastUpdateTime = DateTime.UtcNow,
                    };
                    var document = new DocumentEntity
                    {
                        OriginalFileName = dataIn.File.FileName,
                        StorageKey = storageKey,
                        ContentType = dataIn.File.ContentType,
                        SizeBytes = dataIn.File.Length,
                        Contract = contract,
                    };

                    var added = await _unitOfWork.GetContractRepository().AddAsync(contract);
                    if (added.IsFailure)
                        return added.Error;

                    var documentAdded = await _unitOfWork.GetDocumentRepository().AddAsync(document);
                    if (documentAdded.IsFailure)
                        return documentAdded.Error;

                    var audit = await AddAudit(AuditAction.ContractCreated, contract, document, contract.Title);
                    if (audit.IsFailure)
                        return audit.Error;

                    // Written inside the transaction, so a failed write rolls back the rows
                    await using var content = dataIn.File.OpenReadStream();
                    var saved = await _fileStorage.SaveAsync(storageKey, content);
                    if (saved.IsFailure)
                        return saved.Error;

                    return code;
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // Soft delete; the file stays on disk
        public async Task<Result<bool, ResponseError>> Delete(string code)
        {
            try
            {
                var contractFromDb = await _unitOfWork.GetContractRepository().GetByCode(code);
                if (contractFromDb.IsFailure)
                    return contractFromDb.Error;

                var contract = contractFromDb.Value;
                var removed = _unitOfWork.GetContractRepository().Remove(contract);
                if (removed.IsFailure)
                    return removed.Error;

                var audit = await AddAudit(AuditAction.ContractDeleted, contract, description: contract.Title);
                if (audit.IsFailure)
                    return audit.Error;

                var completed = await _unitOfWork.CompleteAsync();
                if (completed.IsFailure)
                    return completed.Error;

                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // Navigations instead of ids, so rows that are not saved yet get linked on save
        private async Task<Result<bool, ResponseError>> AddAudit(
            AuditAction action,
            ContractEntity contract,
            DocumentEntity? document = null,
            string? description = null)
        {
            var added = await _unitOfWork.GetAuditLogRepository().AddAsync(new AuditLogEntity
            {
                Time = DateTime.UtcNow,
                UserId = UserId,
                Action = action,
                Contract = contract,
                Document = document,
                Description = description,
            });
            if (added.IsFailure)
                return added.Error;

            return true;
        }
    }
}
