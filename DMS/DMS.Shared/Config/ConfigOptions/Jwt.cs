using System.ComponentModel.DataAnnotations;

namespace DMS.Shared.Config.ConfigOptions
{
    // Signs the tokens issued on login
    public class Jwt
    {
        [Required(ErrorMessage = "Jwt.Secret is required.")]
        [MinLength(32, ErrorMessage = "Jwt.Secret must have at least 32 characters.")]
        public string Secret { get; set; }

        [Range(1, 1440, ErrorMessage = "Jwt.ExpireMinutes must be between 1 and 1440.")]
        public int ExpireMinutes { get; set; } = 180;
    }
}
