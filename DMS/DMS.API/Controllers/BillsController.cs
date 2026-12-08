using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Bill.DataIn;
using DMS.Library.Services.Models.Bill.DataOut;
using DMS.Library.Services.Models.Process.DataOut;
using DMS.Shared.Commons;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // TODO: remove once login exists
    [AllowAnonymous]
    public class BillsController(IBillService _billService, IProcessService _processService) : BaseController
    {
        /// <summary>
        /// One page of bills of exchange, sorted by last update, filtered by code and company.
        /// </summary>
        [HttpPost("billQuery")]
        [ProducesResponseType(typeof(PaginationDataOut<BillDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> BillQuery(
            QueryBillDataIn dataIn,
            [FromServices] IValidator<QueryBillDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _billService.Query(dataIn));
        }

        /// <summary>
        /// Amount, dates and maturity status of one bill, for the page of its "Tok menice" process.
        /// </summary>
        [HttpGet("getBill/{code}")]
        [ProducesResponseType(typeof(BillDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBill(string code)
        {
            return HandleResult(await _billService.Get(code));
        }

        /// <summary>
        /// Steps of the "Tok menice" template, for a new bill that is not saved yet.
        /// </summary>
        [HttpGet("getBillTemplate")]
        [ProducesResponseType(typeof(List<StepDetailsDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetBillTemplate()
        {
            return HandleResult(await _processService.GetTemplate(ProcessCodePrefix.Bill));
        }

        /// <summary>
        /// Creates a bill with its "Tok menice" process, together with the process's first file, so it is never saved empty. Returns its code (MNC-2026-0001, ...).
        /// </summary>
        [HttpPost("createBill")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateBill(
            [FromForm] CreateBillDataIn dataIn,
            [FromServices] IValidator<CreateBillDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _billService.Create(dataIn));
        }
    }
}
