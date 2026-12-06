using CSharpFunctionalExtensions;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Library.Repositories.UOWs;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Process.DataIn;
using DMS.Library.Services.Models.Process.DataOut;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Services.Implementations
{
    // Shared by all process modules; a module is chosen by its template's code prefix
    public class ProcessService(
        IUnitOfWork _unitOfWork,
        IFileStorage _fileStorage,
        ILogger<ProcessService> _logger
        ) : IProcessService
    {
        // TODO: the signed-in user once login exists
        private static readonly Guid UserId = Guid.Empty;

        public async Task<Result<PaginationDataOut<ProcessDataOut>, ResponseError>> Query(string codePrefix, QueryProcessDataIn dataIn)
        {
            try
            {
                var processesFromDb = await _unitOfWork.GetProcessRepository().QueryProcesses(codePrefix, dataIn);
                if (processesFromDb.IsFailure)
                    return processesFromDb.Error;

                return new PaginationDataOut<ProcessDataOut>
                {
                    Count = processesFromDb.Value.Count,
                    Data = processesFromDb.Value.Data.Select(x => new ProcessDataOut(x)).ToList(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<ProcessStatisticsDataOut, ResponseError>> GetStatistics(string codePrefix)
        {
            try
            {
                var countsFromDb = await _unitOfWork.GetProcessRepository().GetStatusCounts(codePrefix);
                if (countsFromDb.IsFailure)
                    return countsFromDb.Error;

                var counts = countsFromDb.Value;
                return new ProcessStatisticsDataOut
                {
                    MissingDocuments = counts.GetValueOrDefault(ProcessStatus.MissingDocuments),
                    PendingVerification = counts.GetValueOrDefault(ProcessStatus.PendingVerification),
                    AwaitingCompletion = counts.GetValueOrDefault(ProcessStatus.AwaitingCompletion),
                    Completed = counts.GetValueOrDefault(ProcessStatus.Completed),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<ProcessDetailsDataOut, ResponseError>> Get(string code)
        {
            try
            {
                var processFromDb = await _unitOfWork.GetProcessRepository().GetByCode(code, asNoTracking: true);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                return new ProcessDetailsDataOut(processFromDb.Value);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        // Steps of the template for a draft, before the process exists
        public async Task<Result<List<StepDetailsDataOut>, ResponseError>> GetTemplate(string codePrefix)
        {
            try
            {
                var processTypeFromDb = await _unitOfWork.GetProcessTypeRepository().GetActiveByCodePrefix(codePrefix);
                if (processTypeFromDb.IsFailure)
                    return processTypeFromDb.Error;

                return processTypeFromDb.Value.StepDefinitions.Select(d => new StepDetailsDataOut(d)).ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<string, ResponseError>> Create(string codePrefix, CreateProcessDataIn dataIn)
        {
            try
            {
                var processTypeFromDb = await _unitOfWork.GetProcessTypeRepository().GetActiveByCodePrefix(codePrefix);
                if (processTypeFromDb.IsFailure)
                    return processTypeFromDb.Error;

                var definition = processTypeFromDb.Value.StepDefinitions.FirstOrDefault(d => d.DmsId == dataIn.StepDefinitionId);
                if (definition == null)
                    return new ResponseError(ResponseErrorCode.BadRequest, "The step doesn't belong to this template.");

                DocumentRequirementEntity? requirement = null;
                if (dataIn.RequirementId != null)
                {
                    requirement = definition.DocumentRequirements.FirstOrDefault(r => r.DmsId == dataIn.RequirementId);
                    if (requirement == null)
                        return new ResponseError(ResponseErrorCode.BadRequest, "The requested document doesn't belong to this step.");
                }

                var company = await GetOrCreateCompany(dataIn);
                if (company.IsFailure)
                    return company.Error;

                return await _unitOfWork.CreateResilientTransaction().ExecuteAsync<Result<string, ResponseError>>(async () =>
                {
                    var year = DateTime.UtcNow.Year;
                    var sequence = await _unitOfWork.GetCodeSequenceRepository().GetNextValue(codePrefix, year);
                    if (sequence.IsFailure)
                        return sequence.Error;

                    var process = new ProcessEntity
                    {
                        Code = $"{codePrefix}-{year}-{sequence.Value:0000}",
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

                    var step = process.Steps.First(s => s.StepDefinitionId == definition.Id);
                    var attached = await AttachDocument(process, step, definition, requirement, dataIn.File);
                    if (attached.IsFailure)
                        return attached.Error;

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
                    return new ResponseError(ResponseErrorCode.BadRequest, "The process is completed.");

                DocumentRequirementEntity? requirement = null;
                if (dataIn.RequirementId != null)
                {
                    requirement = step.StepDefinition.DocumentRequirements.FirstOrDefault(r => r.DmsId == dataIn.RequirementId);
                    if (requirement == null)
                        return new ResponseError(ResponseErrorCode.BadRequest, "The requested document doesn't belong to this step.");
                }

                return await _unitOfWork.CreateResilientTransaction().ExecuteAsync<Result<bool, ResponseError>>(async () =>
                {
                    var attached = await AttachDocument(step.Process, step, step.StepDefinition, requirement, dataIn.File);
                    if (attached.IsFailure)
                        return attached.Error;

                    var reset = await ResetVerification(step);
                    if (reset.IsFailure)
                        return reset.Error;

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
                    return new ResponseError(ResponseErrorCode.BadRequest, "The process is completed.");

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
                    return new ResponseError(ResponseErrorCode.BadRequest, "The process is completed.");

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
                var processFromDb = await _unitOfWork.GetProcessRepository().GetByCode(code);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                var process = processFromDb.Value;
                if (ProcessStatusRules.GetStatus(process) != ProcessStatus.AwaitingCompletion)
                    return new ResponseError(ResponseErrorCode.BadRequest, "Only a process with all steps verified can be completed.");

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
                var processFromDb = await _unitOfWork.GetProcessRepository().GetByCode(code);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                var process = processFromDb.Value;
                if (!process.IsCompleted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "The process is not completed.");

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

        // Soft delete; steps and files stay, but the process no longer shows anywhere
        public async Task<Result<bool, ResponseError>> Delete(string code)
        {
            try
            {
                var processFromDb = await _unitOfWork.GetProcessRepository().GetByCode(code);
                if (processFromDb.IsFailure)
                    return processFromDb.Error;

                var process = processFromDb.Value;
                if (process.IsCompleted)
                    return new ResponseError(ResponseErrorCode.BadRequest, "A completed process has to be reopened before it can be deleted.");

                var removed = _unitOfWork.GetProcessRepository().Remove(process);
                if (removed.IsFailure)
                    return removed.Error;

                var audit = await AddAudit(AuditAction.ProcessDeleted, process, description: process.Company.Name);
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

        // Adds the document row and its audit, then writes the file. Called inside a transaction,
        // so a failed write rolls back the rows
        private async Task<Result<bool, ResponseError>> AttachDocument(
            ProcessEntity process,
            StepEntity step,
            StepDefinitionEntity definition,
            DocumentRequirementEntity? requirement,
            IFormFile file)
        {
            var storageKey = $"{process.Code}_{StorageKey.Sanitize(process.Company.Name)}"
                + $"/{definition.Order:00}_{StorageKey.Sanitize(definition.Name)}"
                + $"/{StorageKey.FileName(file.FileName)}";

            var document = new DocumentEntity
            {
                OriginalFileName = file.FileName,
                StorageKey = storageKey,
                ContentType = file.ContentType,
                SizeBytes = file.Length,
                Step = step,
                RequirementId = requirement?.Id,
            };

            var added = await _unitOfWork.GetDocumentRepository().AddAsync(document);
            if (added.IsFailure)
                return added.Error;

            var audit = await AddAudit(AuditAction.DocumentAttached, process, step, document, file.FileName);
            if (audit.IsFailure)
                return audit.Error;

            await using var content = file.OpenReadStream();
            var saved = await _fileStorage.SaveAsync(storageKey, content);
            if (saved.IsFailure)
                return saved.Error;

            return true;
        }

        private async Task<Result<CompanyEntity, ResponseError>> GetOrCreateCompany(CreateProcessDataIn dataIn)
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
            return new CompanyEntity { Name = name, CountryCode = dataIn.CountryCode?.ToUpperInvariant() ?? "RS" };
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
