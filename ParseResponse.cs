using System.Text.Json.Serialization;

record ParseResponse(
    [property: JsonPropertyName("url")] string Url,
    [property: JsonPropertyName("path")] string SavePath,
    [property: JsonPropertyName("status")] bool Status
);