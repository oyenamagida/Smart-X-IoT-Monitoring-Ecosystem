using System.Text.Json;
using System.Text.Json.Serialization;

namespace SmartX.Web.Services;

public static class SmartXJsonOptions
{
    public static readonly JsonSerializerOptions Default = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
}