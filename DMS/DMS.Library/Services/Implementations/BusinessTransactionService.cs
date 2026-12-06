using CSharpFunctionalExtensions;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Library.Repositories.UOWs;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using DMS.Library.Services.Models.BusinessTransaction.DataOut;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Services.Implementations
{
    public class BusinessTransactionService(
        IUnitOfWork _unitOfWork,
        IFileStorage _fileStorage,
        ILogger<BusinessTransactionService> _logger
        ) : IBusinessTransactionService
    {
        private const string CodePrefix = "TRX";

        // TODO: the signed-in user once login exists
        private static readonly Guid UserId = Guid.Empty;

        public async Task<Result<PaginationDataOut<BusinessTransactionDataOut>, ResponseError>> Query(QueryBusinessTransactionDataIn dataIn)
        {
            try
            {
                var processesFromDb = await _unitOfWork.GetProcessRepository().QueryBusinessTransactions(dataIn);
                if (processesFromDb.IsFailure)
                    return processesFromDb.Error;

                return new PaginationDataOut<BusinessTransactionDataOut>
                {
                    Count = processesFromDb.Value.Count,
                    Data = processesFromDb.Value.Data.Select(x => new BusinessTransactionDataOut(x)).ToList(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<BusinessTransactionStatisticsDataOut, ResponseError>> GetStatistics()
        {
            try
            {
                var countsFromDb = await _unitOfWork.GetProcessRepository().GetBusinessTransactionStatusCounts();
                if (countsFromDb.IsFailure)
                    return countsFromDb.Error;

                var counts = countsFromDb.Value;
                return new BusinessTransactionStatisticsDataOut
                {
                    MissingDocuments = counts.GetValueOrDefault(BusinessTransactionStatus.MissingDocuments),
                    PendingVerification = counts.GetValueOrDefault(BusinessTransactionStatus.PendingVerification),
                    AwaitingCompletion = counts.GetValueOrDefault(BusinessTransactionStatus.AwaitingCompletion),
                    Completed = counts.GetValueOrDefault(BusinessTransactionStatus.Completed),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<BusinessTransactionDetailsDataOut, ResponseError>> Get(string code)
        {
            try
            {
                var processFromDb = await _unitOfWork.GetProcessRepository().GetBusinessTransactionByCode(code, asNoTracking: true);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                return new BusinessTransactionDetailsDataOut(processFromDb.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<string, ResponseError>> Create(CreateBusinessTransactionDataIn dataIn)
        {
            try
            {
                var processTypeFromDb = await _unitOfWork.GetProcessTypeRepository().GetActiveByModule(ProcessModule.BusinessTransaction);
                if (processTypeFromDb.IsFailure)
                    return processTypeFromDb.Error;

                var company = await GetOrCreateCompany(dataIn);
                if (company.IsFailure)
                    return company.Error;

                return await _unitOfWork.CreateResilientTransaction().ExecuteAsync<Result<string, ResponseError>>(async () =>
                {
                    var year = DateTime.UtcNow.Year;
                    var sequence = await _unitOfWork.GetCodeSequenceRepository().GetNextValue(CodePrefix, year);
                    if (sequence.IsFailure)
                        return sequence.Error;

                    var process = new ProcessEntity
                    {
                        Code = $"{CodePrefix}-{year}-{sequence.Value:0000}",
                        Company = company.Value,
                        ProcessTypeId = processTypeFromDb.Value.Id,
                        LastUpdateTime = DateTime.UtcNow,
                        Steps = processTypeFromDb.Value.StepDefinitions
                            .Select(d => new StepEntity { StepDefinitionId = d.Id })
                            .ToList(),
                    };

                    var added = await _unitOfWork.GetProcessRepository().AddAsync(process);
                    if (added.IsFailure)
                        return added.Error;

                    var audit = await AddAudit(AuditAction.ProcessCreated, process, description: company.Value.Name);
                    if (audit.IsFailure)
                        return audit.Error;

                    return process.Code;
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<bool, ResponseError>> UploadStepDocument(UploadStepDocumentDataIn dataIn)
        {
            try
            {
                var stepFromDb = await _unitOfWork.GetStepRepository().GetWithProcess(dataIn.StepId);
                if (stepFromDb.IsFailure)
                    return stepFromDb.Error;

                var step = stepFromDb.Value;
                if (step.Process.IsCompleted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "The business transaction is completed.");

                DocumentRequirementEntity? requirement = null;
                if (dataIn.RequirementId != null)
                {
                    requirement = step.StepDefinition.DocumentRequirements.FirstOrDefault(r => r.DmsId == dataIn.RequirementId);
                    if (requirement == null)
                        return new ResponseError(ResponseErrorCode.BadRequest, "The requested document doesn't belong to this step.");
                }

                var definition = step.StepDefinition;
                var storageKey = $"{step.Process.Code}_{StorageKey.Sanitize(step.Process.Company.Name)}"
                    + $"/{definition.Order:00}_{StorageKey.Sanitize(definition.Name)}"
                    + $"/{StorageKey.FileName(dataIn.File.FileName)}";

                return await _unitOfWork.CreateResilientTransaction().ExecuteAsync<Result<bool, ResponseError>>(async () =>
                {
                    var document = new DocumentEntity
                    {
                        OriginalFileName = dataIn.File.FileName,
                        StorageKey = storageKey,
                        ContentType = dataIn.File.ContentType,
                        SizeBytes = dataIn.File.Length,
                        StepId = step.Id,
                        RequirementId = requirement?.Id,
                    };

                    var added = await _unitOfWork.GetDocumentRepository().AddAsync(document);
                    if (added.IsFailure)
                        return added.Error;

                    var audit = await AddAudit(AuditAction.DocumentAttached, step.Process, step, document, dataIn.File.FileName);
                    if (audit.IsFailure)
                        return audit.Error;

                    var reset = await ResetVerification(step);
                    if (reset.IsFailure)
                        return reset.Error;

                    // Written inside the transaction, so a failed write rolls back the rows
                    await using var content = dataIn.File.OpenReadStream();
                    var saved = await _fileStorage.SaveAsync(storageKey, content);
                    if (saved.IsFailure)
                        return saved.Error;

                    return true;
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // Soft delete; the file stays on disk
        public async Task<Result<bool, ResponseError>> DeleteStepDocument(Guid documentId)
        {
            try
            {
                var documentFromDb = await _unitOfWork.GetDocumentRepository().GetStepDocument(documentId);
                if (documentFromDb.IsFailure)
                    return documentFromDb.Error;

                var document = documentFromDb.Value;
                var step = document.Step!;
                if (step.Process.IsCompleted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "The business transaction is completed.");

                var removed = _unitOfWork.GetDocumentRepository().Remove(document);
                if (removed.IsFailure)
                    return removed.Error;

                var audit = await AddAudit(AuditAction.DocumentDeleted, step.Process, step, document, document.OriginalFileName);
                if (audit.IsFailure)
                    return audit.Error;

                var reset = await ResetVerification(step);
                if (reset.IsFailure)
                    return reset.Error;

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

        public async Task<Result<bool, ResponseError>> VerifyStep(Guid stepId)
        {
            try
            {
                var stepFromDb = await _unitOfWork.GetStepRepository().GetWithProcess(stepId);
                if (stepFromDb.IsFailure)
                    return stepFromDb.Error;

                var step = stepFromDb.Value;
                if (step.Process.IsCompleted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "The business transaction is completed.");

                if (ProcessStatusRules.GetStepStatus(step) != StepStatus.Submitted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "Only a step with all required documents submitted can be verified.");

                step.IsVerified = true;
                step.LastUpdateTime = DateTime.UtcNow;

                var audit = await AddAudit(AuditAction.StepVerified, step.Process, step, description: step.StepDefinition.Name);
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

        public async Task<Result<bool, ResponseError>> Complete(string code)
        {
            try
            {
                var processFromDb = await _unitOfWork.GetProcessRepository().GetBusinessTransactionByCode(code);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                var process = processFromDb.Value;
                if (ProcessStatusRules.GetStatus(process) != BusinessTransactionStatus.AwaitingCompletion)
                    return new ResponseError(ResponseErrorCode.BadRequest, "Only a business transaction with all steps verified can be completed.");

                process.IsCompleted = true;
                process.LastUpdateTime = DateTime.UtcNow;

                var audit = await AddAudit(AuditAction.ProcessCompleted, process);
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

        // TODO: admin only once roles exist
        public async Task<Result<bool, ResponseError>> Reopen(string code)
        {
            try
            {
                var processFromDb = await _unitOfWork.GetProcessRepository().GetBusinessTransactionByCode(code);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                var process = processFromDb.Value;
                if (!process.IsCompleted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "The business transaction is not completed.");

                process.IsCompleted = false;
                process.LastUpdateTime = DateTime.UtcNow;

                var audit = await AddAudit(AuditAction.ProcessReopened, process);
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

        private async Task<Result<CompanyEntity, ResponseError>> GetOrCreateCompany(CreateBusinessTransactionDataIn dataIn)
        {
            if (dataIn.CompanyId != null)
                return await _unitOfWork.GetCompanyRepository().GetByDmsIdAsync(dataIn.CompanyId);

            var name = dataIn.CompanyName!.Trim();
            var existing = await _unitOfWork.GetCompanyRepository().GetByName(name);
            if (existing.IsSuccess)
                return existing.Value;
            if (existing.Error.ErrorCode != ResponseErrorCode.Database_NotFound)
                return existing.Error;

            // Saved together with the process
            return new CompanyEntity { Name = name, CountryCode = "RS" };
        }

        // Adding or removing a file means the step has to be checked again
        private async Task<Result<bool, ResponseError>> ResetVerification(StepEntity step)
        {
            if (!step.IsVerified)
                return true;

            step.IsVerified = false;
            step.LastUpdateTime = DateTime.UtcNow;

            var audit = await AddAudit(AuditAction.VerificationReset, step.Process, step, description: step.StepDefinition.Name);
            if (audit.IsFailure)
                return audit.Error;

            return true;
        }

        // Navigations instead of ids, so rows that are not saved yet get linked on save
        private async Task<Result<bool, ResponseError>> AddAudit(
            AuditAction action,
            ProcessEntity process,
            StepEntity? step = null,
            DocumentEntity? document = null,
            string? description = null)
        {
            var added = await _unitOfWork.GetAuditLogRepository().AddAsync(new AuditLogEntity
            {
                Time = DateTime.UtcNow,
                UserId = UserId,
                Action = action,
                Process = process,
                Step = step,
                Document = document,
                Description = description,
            });
            if (added.IsFailure)
                return added.Error;

            return true;
        }
    }
}
