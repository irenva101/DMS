using DMS.API.Controllers.Base;
using DMS.Library.Constants;
using DMS.Library.Services.Interfaces;
using DMS.Library.Services.Models.FormTemplate.DataIn;
using DMS.Library.Services.Models.FormTemplate.DataOut;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // TODO: remove once login exists
    [AllowAnonymous]
    public class FormsController(IFormTemplateService _formTemplateService) : BaseController
    {
        /// <summary>
        /// One page of form templates, filtered by name and category, sorted by last update time.
        /// </summary>
        [HttpGet]
        [ProducesResponseType(typeof(QueryFormDataOut), StatusCodes.Status200OK)]
        public async Task<IActionResult> Query([FromQuery] QueryFormDataIn dataIn)
        {
            return HandleResult(await _formTemplateService.Query(dataIn));
        }

        /// <summary>
        /// Distinct categories of existing form templates, sorted by name.
        /// </summary>
        [HttpGet("categories")]
        [ProducesResponseType(typeof(List<string>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetCategories()
        {
            return HandleResult(await _formTemplateService.GetCategories());
        }

        /// <summary>
        /// Adds a form template with its file. The code (OBR-001, ...) is generated.
        /// </summary>
        [HttpPost]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(FileRules.MaxFileSizeBytes)]
        [ProducesResponseType(typeof(FormTemplateDataOut), StatusCodes.Status200OK)]
        public async Task<IActionResult> Create([FromForm] CreateFormTemplateDataIn dataIn)
        {
            return HandleResult(await _formTemplateService.Create(dataIn));
        }

        /// <summary>
        /// Deletes a form template. The file stays on disk.
        /// </summary>
        [HttpDelete("{code}")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        public async Task<IActionResult> Delete(string code)
        {
            return HandleResult(await _formTemplateService.Delete(code));
        }
    }
}
