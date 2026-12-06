using DMS.API.Controllers.Base;
using DMS.Library.Services.Interfaces;
using DMS.Shared.Commons;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    // TODO: remove once login exists
    [AllowAnonymous]
    public class CompaniesController(ICompanyService _companyService) : BaseController
    {
        /// <summary>
        /// All companies for dropdown elements, sorted by name. The value is the company's id.
        /// </summary>
        [HttpGet("getAllCompaniesForOptions")]
        [ProducesResponseType(typeof(List<DictionaryItem<Guid>>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> GetAllCompaniesForOptions()
        {
            return HandleResult(await _companyService.GetAllForOptions());
        }
    }
}
