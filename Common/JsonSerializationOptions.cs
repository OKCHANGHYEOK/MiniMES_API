using System.Text.Json;

namespace MiniMES_API.Common;

public static class JsonSerializationOptions
{
    public static readonly JsonSerializerOptions CamelCase = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
