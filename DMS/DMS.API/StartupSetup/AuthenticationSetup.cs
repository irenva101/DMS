using DMS.API.Helper.TokenManager;
using DMS.Shared.Config;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;

namespace DMS.API.StartupSetup
{
    // HeadEnd validates the same kind of token; DMS has no Identity server, so the token is issued on email + password login
    public static class AuthenticationSetup
    {
        public static IServiceCollection SetAuthentication(this IServiceCollection services, DmsConfig config)
        {
            services.AddScoped<IJwtProvider, JwtProvider>();

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    // Keep claim names as issued ("id", "email", ...), which BaseController reads
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        RequireExpirationTime = true,
                        ValidateLifetime = true,
                        ValidateIssuer = false,
                        ValidateAudience = false,
                        ValidateIssuerSigningKey = true,
                        ClockSkew = TimeSpan.Zero,
                        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config.Jwt.Secret)),
                    };
                });

            return services;
        }
    }
}
