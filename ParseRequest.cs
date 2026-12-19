using System.Diagnostics.CodeAnalysis;

public record ParseRequest
{
    public required Uri Url {get;set;}
    public string SavePath {get;set;}

    [SetsRequiredMembers]
    public ParseRequest(string url, string? savePath = null)
    {
        Url = new Uri(url);
        SavePath = savePath ?? 
        Path.Combine(AppPaths.OutputDirectory, Url.Host + Url.AbsolutePath);
    }
}