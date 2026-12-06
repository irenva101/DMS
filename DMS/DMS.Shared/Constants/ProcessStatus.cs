using System.Text.Json.Serialization;

namespace DMS.Shared.Constants
{
    // Computed from steps and documents; only IsCompleted is stored
    [JsonConverter(typeof(JsonStringEnumConverter<ProcessStatus>))]
    public enum ProcessStatus
    {
        MissingDocuments = 0,
        PendingVerification = 1,
        AwaitingCompletion = 2,
        Completed = 3,
    }
}
