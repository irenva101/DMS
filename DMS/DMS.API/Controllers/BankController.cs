using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Process.DataIn;
using DMS.Library.Services.Models.Process.DataOut;
using DMS.Shared.Commons;
using DMS.Shared.Constants;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // Banka; domestic and foreign payments use separate templates (BNK, BNK-I)
    // TODO: remove once login exists
    [AllowAnonymous]
    public class BankController(IProcessService _processService) : BaseController
    {
        /// <summary>
        /// One page of bank payments of the given type, newest first, filtered by search, status and company.
        /// </summary>
        [HttpPost("bankPaymentQuery")]
        [ProducesResponseType(typeof(PaginationDataOut<ProcessDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> BankPaymentQuery(
            QueryProcessByCustomerTypeDataIn dataIn,
            [FromServices] IValidator<QueryProcessByCustomerTypeDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _processService.Query(ProcessCodePrefix.ForBank(dataIn.CustomerType), dataIn));
        }

        /// <summary>
        /// Number of bank payments of the given type per status.
        /// </summary>
        [HttpGet("getBankPaymentStatistics/{customerType}")]
        [ProducesResponseType(typeof(ProcessStatisticsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBankPaymentStatistics(CustomerType customerType)
        {
            return HandleResult(await _processService.GetStatistics(ProcessCodePrefix.ForBank(customerType)));
        }

        /// <summary>
        /// Steps of the payment type's template, for a new payment that is not saved yet.
        /// </summary>
        [HttpGet("getBankPaymentTemplate/{customerType}")]
        [ProducesResponseType(typeof(List<StepDetailsDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBankPaymentTemplate(CustomerType customerType)
        {
            return HandleResult(await _processService.GetTemplate(ProcessCodePrefix.ForBank(customerType)));
        }

        /// <summary>
        /// Creates a bank payment with all steps of the template, together with its first file, so it is never saved empty. Returns its code (BNK-2026-0001, ...).
        /// </summary>
        [HttpPost("createBankPayment")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBankPayment(
            [FromForm] CreateProcessByCustomerTypeDataIn dataIn,
            [FromServices] IValidator<CreateProcessByCustomerTypeDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _processService.Create(ProcessCodePrefix.ForBank(dataIn.CustomerType), dataIn));
        }
    }
}
