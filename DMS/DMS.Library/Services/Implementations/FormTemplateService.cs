using CSharpFunctionalExtensions;
using DMS.Library.Constants;
using DMS.Library.Helpers;
using DMS.Library.Repositories.Models;
using DMS.Library.Repositories.UOWs;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.FormTemplate.DataIn;
using DMS.Library.Services.Models.FormTemplate.DataOut;
using DMS.Shared.Commons;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DMS.Library.Services.Implementations
{
    public class FormTemplateService(IUnitOfWork _unitOfWork, IFileStorage _fileStorage, ILogger<FormTemplateService> _logger) : IFormTemplateService
    {
        public async Task<Result<QueryFormDataOut, ResponseError>> Query(QueryFormDataIn dataIn)
        {
            try
            {
                if (dataIn.Page < 1 || dataIn.PageSize < 1)
                    return new ResponseError(ResponseErrorCode.BadRequest, "Page and page size must be at least 1.");

                var formsFromDb = await _unitOfWork.GetFormTemplateRepository().Query(dataIn);
                if (formsFromDb.IsFailure)
                    return formsFromDb.Error;

                return new QueryFormDataOut
                {
                    Count = formsFromDb.Value.Count,
                    Data = formsFromDb.Value.Data.Select(x => new FormTemplateDataOut(x)).ToList(),
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<List<string>, ResponseError>> GetCategories()
        {
            try
            {
                var categoriesFromDb = await _unitOfWork.GetFormTemplateRepository().GetCategories();
                if (categoriesFromDb.IsFailure)
                    return categoriesFromDb.Error;

                return categoriesFromDb.Value;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error: {ExceptionMessage}", ex.Message);
                return new ResponseError(ResponseErrorCode.Exception, "An error occurred.");
            }
        }

        public async Task<Result<FormTemplateDataOut, ResponseError>> Create(CreateFormTemplateDataIn dataIn)
        {
            if (string.IsNullOrWhiteSpace(dataIn.Name) || string.IsNullOrWhiteSpace(dataIn.Category))
                return new ResponseError(ResponseErrorCode.BadRequest, "Name and category are required.");

            if (dataIn.File == null || dataIn.File.Length == 0)
                return new ResponseError(ResponseErrorCode.BadRequest, "The file is empty.");

            if (dataIn.File.Length > FileRules.MaxFileSizeBytes)
                return new ResponseError(ResponseErrorCode.BadRequest, "The file is larger than 50 MB.");

            if (!FileRules.AllowedExtensions.Contains(Path.GetExtension(dataIn.File.FileName).ToLowerInvariant()))
                return new ResponseError(ResponseErrorCode.BadRequest, "This file type is not allowed.");

            return await _unitOfWork.CreateResilientTransaction().ExecuteAsync<Result<FormTemplateDataOut, ResponseError>>(async () =>
            {
                var sequence = await _unitOfWork.GetCodeSequenceRepository().GetNextValue("OBR", 0);
                if (sequence.IsFailure)
                    return sequence.Error;

                var code = $"OBR-{sequence.Value:000}";
                var name = dataIn.Name.Trim();
                var storageKey = $"Obrasci/{code}_{StorageKey.Sanitize(name)}/{StorageKey.FileName(dataIn.File.FileName)}";

                var form = new FormTemplateEntity
                {
                    Code = code,
                    Name = name,
                    Category = dataIn.Category.Trim(),
                    // Not set by the repository on add; the list sorts by it
                    LastUpdateTime = DateTime.UtcNow,
                    Documents =
                    [
                        new DocumentEntity
                        {
                            OriginalFileName = dataIn.File.FileName,
                            StorageKey = storageKey,
                            ContentType = dataIn.File.ContentType,
                            SizeBytes = dataIn.File.Length,
                        }
                    ],
                };

                var added = await _unitOfWork.GetFormTemplateRepository().AddAsync(form);
                if (added.IsFailure)
                    return added.Error;

                // Written inside the transaction, so a failed write rolls back the rows
                await using var content = dataIn.File.OpenReadStream();
                var saved = await _fileStorage.SaveAsync(storageKey, content);
                if (saved.IsFailure)
                    return saved.Error;

                return new FormTemplateDataOut(form);
            });
        }

        // Soft delete; the file stays on disk
        public async Task<Result<bool, ResponseError>> Delete(string code)
        {
            var form = await _unitOfWork.GetFormTemplateRepository().FindSingleAsync(
                filter: f => !f.IsDeleted && f.Code == code,
                include: q => q.Include(f => f.Documents.Where(d => !d.IsDeleted)));

            if (form.IsFailure)
                return form.Error;

            _unitOfWork.GetFormTemplateRepository().Remove(form.Value);
            _unitOfWork.GetDocumentRepository().RemoveRange(form.Value.Documents);

            var completed = await _unitOfWork.CompleteAsync();
            if (completed.IsFailure)
                return completed.Error;

            return true;
        }
    }
}
