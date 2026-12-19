using System.Diagnostics;
using System.Text.Json;

class ParserManager
{
    private readonly ProcessStartInfo _info = new("Parser/.venv-camoufox/bin/python", "Parser/bridge.py")
    {
        UseShellExecute = false,
        RedirectStandardInput = true,
        RedirectStandardOutput = true
    };

    public async Task ParseAsync(params ParseRequest[] requests)
    {
        using var python = Process.Start(_info)!;
        try
        {
            for (int i = 0; i < requests.Length; i++)
            {
                var request = JsonSerializer.Serialize(
                    new { url = requests[i].Url, path = requests[i].SavePath });

                await python.StandardInput.WriteLineAsync(request);
                await python.StandardInput.FlushAsync();

                ParseResponse? response = null;
                while (response is null)
                {
                    var line = await python.StandardOutput.ReadLineAsync() ??
                        throw new InvalidOperationException("Python завершился, смотрите stderr");

                    if (!line.TrimStart().StartsWith('{'))
                    {
                        Console.Error.WriteLine($"[stdout не JSON] {line}");
                        continue;
                    }
                    response = JsonSerializer.Deserialize<ParseResponse>(line);
                }

                Console.WriteLine(response.Status
                    ? $"Страница {response.Url} сохранена по пути {response.SavePath}"
                    : $"Ошибка сохранения страницы {response.Url}");
            }
        }
        finally
        {
            try { python.StandardInput.Close(); } catch { }
            if (!python.WaitForExit(10_000))
                python.Kill(entireProcessTree: true);
        }
    }
}