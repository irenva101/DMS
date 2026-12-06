using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Contract.DataIn;
using DMS.Library.Services.Models.Contract.DataOut;
using DMS.Shared.Commons;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // TODO: remove once login exists
    [AllowAnonymous]
    public class ContractsController(IContractService _contractService) : BaseController
    {
        /// <summary>
        /// One page of contracts, newest first, filtered by search, status and company.
        /// </summary>
        [HttpPost("contractQuery")]
        [ProducesResponseType(typeof(PaginationDataOut<ContractDataOut>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ContractQuery(
            QueryContractDataIn dataIn,
            [FromServices] IValidator<QueryContractDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _contractService.Query(dataIn));
        }

        /// <summary>
        /// Number of contracts per status, over all of them.
        /// </summary>
        [HttpGet("getContractStatistics")]
        [ProducesResponseType(typeof(ContractStatisticsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetContractStatistics()
        {
            return HandleResult(await _contractService.GetStatistics());
        }

        /// <summary>
        /// Adds a contract together with its file. Returns its code (CTR-2026-0001, ...).
        /// </summary>
        [HttpPost("createContract")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CreateContract(
            [FromForm] CreateContractDataIn dataIn,
            [FromServices] IValidator<CreateContractDataIn> validator)
        {
            var validationResult = await validator.ValidateAsync(dataIn);
            if (!validationResult.IsValid)
                return HandleValidationProblem(validationResult);

            return HandleResult(await _contractService.Create(dataIn));
        }

        /// <summary>
        /// Soft deletes a contract. The file stays on disk.
        /// </summary>
        [HttpDelete("deleteContract/{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteContract(string code)
        {
            return HandleResult(await _contractService.Delete(code));
        }
    }
}
