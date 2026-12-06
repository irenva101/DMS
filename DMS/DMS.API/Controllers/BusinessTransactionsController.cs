using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Process.DataIn;
using DMS.Library.Services.Models.Process.DataOut;
using DMS.Shared.Commons;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // TODO: remove once login exists
    [AllowAnonymous]
    public class BusinessTransactionsController(IProcessService _processService) : BaseController
    {
        /// <summary>
        /// One page of business transactions, newest first, filtered by search and status.
        /// </summary>
        [HttpPost("businessTransactionQuery")]
        [ProducesResponseType(typeof(PaginationDataOut<ProcessDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> BusinessTransactionQuery(
            QueryProcessDataIn dataIn,
            [FromServices] IValidator<QueryProcessDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _processService.Query(ProcessCodePrefix.BusinessTransaction, dataIn));
        }

        /// <summary>
        /// Number of business transactions per status, over all of them.
        /// </summary>
        [HttpGet("getStatistics")]
        [ProducesResponseType(typeof(ProcessStatisticsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetStatistics()
        {
            return HandleResult(await _processService.GetStatistics(ProcessCodePrefix.BusinessTransaction));
        }

        /// <summary>
        /// Steps of the business transaction template, for a new transaction that is not saved yet.
        /// </summary>
        [HttpGet("getBusinessTransactionTemplate")]
        [ProducesResponseType(typeof(List<StepDetailsDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBusinessTransactionTemplate()
        {
            return HandleResult(await _processService.GetTemplate(ProcessCodePrefix.BusinessTransaction));
        }

        /// <summary>
        /// Creates a business transaction with all steps of the template, together with its first file, so it is never saved empty. Returns its code (TRX-2026-0001, ...).
        /// </summary>
        [HttpPost("createBusinessTransaction")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBusinessTransaction(
            [FromForm] CreateProcessDataIn dataIn,
            [FromServices] IValidator<CreateProcessDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _processService.Create(ProcessCodePrefix.BusinessTransaction, dataIn));
        }
    }
}
