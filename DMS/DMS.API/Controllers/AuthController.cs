using DLMS.Tenants.Services.Interfaces;
using DLMS.Tenants.Services.Models.User.DataIn;
using DMS.API.Controllers.Base;
using DMS.API.Helper.TokenManager;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DMS.API.Controllers
{
    public class AuthController(IUserService _userService, IJwtProvider _jwtProvider) : BaseController
    {
        /// <summary>
        /// Checks the email and password and returns a token for the Authorization: Bearer header.
        /// </summary>
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<IActionResult> Login(LoginDataIn dataIn)
        {
            var user = await _userService.Login(dataIn.Email ?? string.Empty, dataIn.Password ?? string.Empty);
            if (user.IsFailure)
                return HandleResult(user);

            return Ok(_jwtProvider.GenerateJwtToken(user.Value));
        }
    }
}
