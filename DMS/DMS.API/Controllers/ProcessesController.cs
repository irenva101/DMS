using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.Process.DataIn;
using DMS.Library.Services.Models.Process.DataOut;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // Actions on a single process and its steps, the same for every module
    // TODO: remove once login exists
    [AllowAnonymous]
    public class ProcessesController(IProcessService _processService) : BaseController
    {
        /// <summary>
        /// A process (business transaction, distribution, ...) with its steps, requested documents and files.
        /// </summary>
        [HttpGet("getProcess/{code}")]
        [ProducesResponseType(typeof(ProcessDetailsDataOut), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetProcess(string code)
        {
            return HandleResult(await _processService.Get(code));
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

            return HandleResult(await _processService.UploadStepDocument(dataIn));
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
            return HandleResult(await _processService.DeleteStepDocument(id));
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
            return HandleResult(await _processService.VerifyStep(id));
        }

        /// <summary>
        /// Final confirmation once all steps are verified. Locks the process.
        /// </summary>
        [HttpPost("completeProcess/{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> CompleteProcess(string code)
        {
            return HandleResult(await _processService.Complete(code));
        }

        /// <summary>
        /// Unlocks a completed process.
        /// </summary>
        [HttpPost("reopenProcess/{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> ReopenProcess(string code)
        {
            return HandleResult(await _processService.Reopen(code));
        }

        /// <summary>
        /// Soft deletes a process. A completed one has to be reopened first.
        /// </summary>
        [HttpDelete("deleteProcess/{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> DeleteProcess(string code)
        {
            return HandleResult(await _processService.Delete(code));
        }
    }
}
