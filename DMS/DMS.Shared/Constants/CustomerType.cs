using System.Text.Json.Serialization;

namespace DMS.Shared.Constants
{
    // The two tabs of Distribucija Foseko; each has its own process template
    [JsonConverter(typeof(JsonStringEnumConverter<CustomerType>))]
    public enum CustomerType
    {
        Domestic = 0,
        Foreign = 1,
    }
}
