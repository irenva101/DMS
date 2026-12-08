using DLMS.Tenants.Services.Interfaces;
using DMS.Shared.Config;
using DMS.Shared.Helper;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace DMS.API.Helper.TokenManager
{
    // Same claims as HeadEnd's JwtProvider, without the regions and areas DMS doesn't have
    public class JwtProvider(DmsConfig _config) : IJwtProvider
    {
        public string GenerateJwtToken(UserDataOut user)
        {
            var symmetricSecurityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config.Jwt.Secret));

            var claims = new ClaimsIdentity(
                [
                    new Claim("email", user.Email),
                    new Claim("id", user.DmsId.ToString()),
                    new Claim("name", $"{user.FirstName} {user.MiddleName ?? string.Empty} {user.LastName}".Replace("  ", " ").Trim()),
                    new Claim("roleName", user.Role ?? HttpContextHelper.EmptyClaim),
                    new Claim("utility", !user.IsAdmin ? user.Utility : HttpContextHelper.EmptyClaim),
                    new Claim("utilityId", !user.IsAdmin && user.UtilityId != Guid.Empty ? user.UtilityId.ToString() : HttpContextHelper.EmptyClaim),
                    new Claim("isAdmin", user.IsAdmin.ToString()),
                    new Claim("timeZone", user.TimeZone != null ? user.TimeZone.Value.ToString() : HttpContextHelper.EmptyClaim),
                ]
            );

            if (user.RoleId != null)
                claims.AddClaim(new Claim("roleId", user.RoleId.Value.ToString()));

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = claims,
                Expires = DateTime.UtcNow.AddMinutes(_config.Jwt.ExpireMinutes),
                SigningCredentials = new SigningCredentials(symmetricSecurityKey, SecurityAlgorithms.HmacSha256Signature),
            };

            var jwtHandler = new JwtSecurityTokenHandler();
            return jwtHandler.WriteToken(jwtHandler.CreateToken(tokenDescriptor));
        }
    }
}
