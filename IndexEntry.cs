using System.Text.Json;
using System.Text.Json.Serialization;

public class IndexEntry
{
    [JsonPropertyName("seq")] public int Seq {get;set;}
    [JsonPropertyName("url")] public string Url {get;set;} = "";
    [JsonPropertyName("status")] public int Status {get;set;}
    [JsonPropertyName("method")] public string Method {get;set;} = "GET";
    [JsonPropertyName("type")] public string Type {get;set;} = "other";
    [JsonPropertyName("content_type")] public string? ContentType {get;set;}
    [JsonPropertyName("headers")] public JsonElement Headers {get;set;}
    [JsonPropertyName("body_file")] public string? BodyFile {get;set;}
}