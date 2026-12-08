using System.Text.Json.Serialization;

namespace DMS.Shared.Constants
{
    // Computed from the maturity date; not stored
    [JsonConverter(typeof(JsonStringEnumConverter<BillMaturityStatus>))]
    public enum BillMaturityStatus
    {
        Active = 0,
        DueSoon = 1,
        Due = 2,
    }
}
