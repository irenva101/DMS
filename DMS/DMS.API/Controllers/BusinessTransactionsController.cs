using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.BusinessTransaction.DataIn;
using DMS.Library.Services.Models.BusinessTransaction.DataOut;
using DMS.Shared.Commons;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // TODO: remove once login exists
    [AllowAnonymous]
    public class BusinessTransactionsController(IBusinessTransactionService _businessTransactionService) : BaseController
    {
        /// <summary>
        /// One page of business transactions, newest first, filtered by search and status.
        /// </summary>
        [HttpPost("businessTransactionQuery")]
        [ProducesResponseType(typeof(PaginationDataOut<BusinessTransactionDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> BusinessTransactionQuery(
            QueryBusinessTransactionDataIn dataIn,
            [FromServices] IValidator<QueryBusinessTransactionDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _businessTransactionService.Query(dataIn));
        }

        /// <summary>
        /// Number of business transactions per status, over all of them.
        /// </summary>
        [HttpGet("getStatistics")]
        [ProducesResponseType(typeof(BusinessTransactionStatisticsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetStatistics()
        {
            return HandleResult(await _businessTransactionService.GetStatistics());
        }

        /// <summary>
        /// A business transaction with its steps, requested documents and files.
        /// </summary>
        [HttpGet("getBusinessTransaction/{code}")]
        [ProducesResponseType(typeof(BusinessTransactionDetailsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBusinessTransaction(string code)
        {
            return HandleResult(await _businessTransactionService.Get(code));
        }

        /// <summary>
        /// Creates a business transaction with all steps of the template. Returns its code (TRX-2026-0001, ...).
        /// </summary>
        [HttpPost("createBusinessTransaction")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBusinessTransaction(
            CreateBusinessTransactionDataIn dataIn,
            [FromServices] IValidator<CreateBusinessTransactionDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _businessTransactionService.Create(dataIn));
        }

        /// <summary>
        /// Attaches a file to a step, optionally to one of its requested documents. Resets the step's verification.
        /// </summary>
        [HttpPost("uploadStepDocument")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> UploadStepDocument(
            [FromForm] UploadStepDocumentDataIn dataIn,
            [FromServices] IValidator<UploadStepDocumentDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _businessTransactionService.UploadStepDocument(dataIn));
        }

        /// <summary>
        /// Removes a file from a step. The file stays on disk. Resets the step's verification.
        /// </summary>
        [HttpDelete("deleteStepDocument/{id}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteStepDocument(Guid id)
        {
            return HandleResult(await _businessTransactionService.DeleteStepDocument(id));
        }

        /// <summary>
        /// Marks a step as verified. Allowed only when all its required documents are submitted.
        /// </summary>
        [HttpPost("verifyStep/{id}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> VerifyStep(Guid id)
        {
            return HandleResult(await _businessTransactionService.VerifyStep(id));
        }

        /// <summary>
        /// Final confirmation once all steps are verified. Locks the business transaction.
        /// </summary>
        [HttpPost("completeBusinessTransaction/{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CompleteBusinessTransaction(string code)
        {
            return HandleResult(await _businessTransactionService.Complete(code));
        }

        /// <summary>
        /// Unlocks a completed business transaction.
        /// </summary>
        [HttpPost("reopenBusinessTransaction/{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ReopenBusinessTransaction(string code)
        {
            return HandleResult(await _businessTransactionService.Reopen(code));
        }
    }
}
