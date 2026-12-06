using System.Text.Json.Serialization;

namespace DMS.Shared.Constants
{
    // Computed from the expiry date; not stored
    [JsonConverter(typeof(JsonStringEnumConverter<ContractStatus>))]
    public enum ContractStatus
    {
        Active = 0,
        Expiring = 1,
        Expired = 2,
        OpenEnded = 3,
    }
}
