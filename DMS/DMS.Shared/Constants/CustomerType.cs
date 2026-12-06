using System.Text.Json.Serialization;

namespace DMS.Shared.Constants
{
    // Domestic or foreign tab of Distribucija Foseko and Banka; each has its own process template
    [JsonConverter(typeof(JsonStringEnumConverter<CustomerType>))]
    public enum CustomerType
    {
        Domestic = 0,
        Foreign = 1,
    }
}
