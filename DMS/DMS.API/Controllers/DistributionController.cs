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
    // Distribucija Foseko; domestic and foreign customers use separate templates (DIST-D, DIST-I)
    // TODO: remove once login exists
    [AllowAnonymous]
    public class DistributionController(IProcessService _processService) : BaseController
    {
        /// <summary>
        /// One page of distribution cases of the given customer type, newest first, filtered by search, status and company.
        /// </summary>
        [HttpPost("distributionQuery")]
        [ProducesResponseType(typeof(PaginationDataOut<ProcessDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DistributionQuery(
            QueryProcessByCustomerTypeDataIn dataIn,
            [FromServices] IValidator<QueryProcessByCustomerTypeDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _processService.Query(ProcessCodePrefix.ForDistribution(dataIn.CustomerType), dataIn));
        }

        /// <summary>
        /// Number of distribution cases of the given customer type per status.
        /// </summary>
        [HttpGet("getDistributionStatistics/{customerType}")]
        [ProducesResponseType(typeof(ProcessStatisticsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetDistributionStatistics(CustomerType customerType)
        {
            return HandleResult(await _processService.GetStatistics(ProcessCodePrefix.ForDistribution(customerType)));
        }

        /// <summary>
        /// Steps of the customer type's template, for a new case that is not saved yet.
        /// </summary>
        [HttpGet("getDistributionTemplate/{customerType}")]
        [ProducesResponseType(typeof(List<StepDetailsDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetDistributionTemplate(CustomerType customerType)
        {
            return HandleResult(await _processService.GetTemplate(ProcessCodePrefix.ForDistribution(customerType)));
        }

        /// <summary>
        /// Creates a distribution case with all steps of the template, together with its first file, so it is never saved empty. Returns its code (DIST-D-2026-0001, ...).
        /// </summary>
        [HttpPost("createDistribution")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateDistribution(
            [FromForm] CreateProcessByCustomerTypeDataIn dataIn,
            [FromServices] IValidator<CreateProcessByCustomerTypeDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _processService.Create(ProcessCodePrefix.ForDistribution(dataIn.CustomerType), dataIn));
        }
    }
}
