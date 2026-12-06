using System.Text.Json.Serialization;

namespace DMS.Shared.Constants
{
    // Computed from documents; only IsVerified is stored
    [JsonConverter(typeof(JsonStringEnumConverter<StepStatus>))]
    public enum StepStatus
    {
        Missing = 0,
        Submitted = 1,
        Verified = 2,
    }
}
