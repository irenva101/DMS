using DLMS.Tenants.Services.Interfaces;

namespace DMS.API.Helper.TokenManager
{
    public interface IJwtProvider
    {
        string GenerateJwtToken(UserDataOut user);
    }
}
