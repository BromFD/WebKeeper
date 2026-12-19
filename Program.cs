/*
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
*/
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ImageMagick;
using Npgsql;

class Program
{
    public static async Task Main(string[] args)
    {
        /*
        ParserManager parser = new();
        await parser.ParseAsync(
            new ParseRequest("https://backrooms.fandom.com/wiki/Backrooms_Wiki",
            "/home/dev/webkeeper-archive/clean")
        );
        */
        
        /*
        ParserManager parser = new();
        await parser.ParseAsync(new ParseRequest(
            "https://backrooms.fandom.com/wiki/Backrooms_Wiki",
            "/home/dev/webkeeper-archive/test-cs")
        );
        */

        if (args.Contains("--importtest"))
        {
            // dotnet run -- --importtest /путь/к/папке/снимка
            var dir = args[Array.IndexOf(args, "--importtest") + 1];
            Console.WriteLine($"dir = [{dir}]");
            Console.WriteLine($"index.json exists: {File.Exists(Path.Combine(dir, "index.json"))}");
            int fails = 0;
            void Check(bool ok, string name)
            {
                Console.WriteLine($"{(ok ? "OK  " : "FAIL")} {name}");
                if (!ok) fails++;
            }

            var cfg = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false)
                .AddEnvironmentVariables().Build();
            await using var ds = NpgsqlDataSource.Create(cfg.GetConnectionString("WK")!);

            async Task<long> Count(string sql, params object[] p)
            {
                await using var c = ds.CreateCommand(sql);
                foreach (var x in p) c.Parameters.AddWithValue(x);
                return Convert.ToInt64(await c.ExecuteScalarAsync());
            }

            var db = new DatabaseManager();
            var importer = new ArchiveManager();
            var domainName = $"import-test-{Guid.NewGuid():N}.example";

            // --- что ожидаем по index.json ---
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(dir, "index.json")));
            var entries = doc.RootElement.EnumerateArray().ToList();
            var bodyFiles = entries
                .Select(e => e.GetProperty("body_file"))
                .Where(b => b.ValueKind == JsonValueKind.String)
                .Select(b => b.GetString()!).ToList();
            var distinct = bodyFiles.Distinct().ToList();
            var mainUrl = entries.First(e => e.GetProperty("type").GetString() == "document")
                                .GetProperty("url").GetString()!;
            Console.WriteLine($"index.json: {entries.Count} записей, {bodyFiles.Count} с телом, {distinct.Count} уникальных тел");

            // <-- ТВОЙ ВЫЗОВ: подставь свой класс/метод импорта, он должен вернуть Guid снимка
            Task<Guid> Import() => importer.ImportAsync(dir, domainName, mainUrl);

            try
            {
                // 1. ExistsAsync
                var fake = System.Security.Cryptography.SHA256.HashData(Guid.NewGuid().ToByteArray());
                Check(!await db.ExistsAsync<RawData, byte[]>(fake), "ExistsAsync: неизвестный хеш даёт false");

                // 2. Первый импорт
                var rawBefore = await Count("SELECT count(*) FROM raw_data");
                var snap1 = await Import();

                Check(await Count("SELECT count(*) FROM meta WHERE snapshot_id = $1", snap1) == entries.Count,
                    $"meta: {entries.Count} записей");
                Check(await Count("SELECT count(*) FROM meta WHERE snapshot_id = $1 AND hash IS NULL", snap1)
                    == entries.Count - bodyFiles.Count,
                    "meta: hash = NULL ровно у записей без тела");
                Check(await Count("SELECT count(*) FROM snapshots WHERE id = $1 AND status = 'done'", snap1) == 1,
                    "snapshot: status = done");

                // каждое уникальное тело есть в raw_data
                int missing = 0;
                foreach (var f in distinct)
                    if (!await db.ExistsAsync<RawData, byte[]>(Convert.FromHexString(f))) missing++;
                Check(missing == 0, $"raw_data: найдены все {distinct.Count} уникальных тел (не хватает {missing})");

                // 3. Целостность: raw/br распаковываются в байты с тем же SHA-256, avif валиден и меньше оригинала
                int badHash = 0, badAvif = 0, avifCount = 0, brCount = 0, rawCount = 0;
                foreach (var f in distinct)
                {
                    var hash = Convert.FromHexString(f);
                    var row = await db.GetAsync<RawData, byte[]>(hash);
                    if (row is null) continue;
                    var original = await File.ReadAllBytesAsync(Path.Combine(dir, "bodies", f));

                    if (row.Encoding == "avif")
                    {
                        avifCount++;
                        try
                        {
                            using var img = new MagickImage(row.Data);
                            if (img.Format != MagickFormat.Avif || row.Data.Length >= original.Length) badAvif++;
                        }
                        catch { badAvif++; }
                    }
                    else
                    {
                        byte[] decoded = row.Data;
                        if (row.Encoding == "br")
                        {
                            brCount++;
                            using var bs = new BrotliStream(new MemoryStream(row.Data), CompressionMode.Decompress);
                            using var o = new MemoryStream(); bs.CopyTo(o); decoded = o.ToArray();
                        }
                        else rawCount++;

                        if (!System.Security.Cryptography.SHA256.HashData(decoded).SequenceEqual(hash)) badHash++;
                    }
                }
                Console.WriteLine($"  encoding: raw={rawCount}, br={brCount}, avif={avifCount}");
                Check(badHash == 0, $"raw/br: SHA-256 после распаковки совпадает с ключом (ошибок: {badHash})");
                Check(badAvif == 0, $"avif: открываются, формат AVIF, меньше оригинала (ошибок: {badAvif})");

                // 4. Повторный импорт: дедупликация
                var rawAfter1 = await Count("SELECT count(*) FROM raw_data");
                var snap2 = await Import();
                var rawAfter2 = await Count("SELECT count(*) FROM raw_data");
                Check(rawAfter2 == rawAfter1, "повторный импорт: raw_data не выросла");
                Check(await Count("SELECT count(*) FROM meta WHERE snapshot_id = $1", snap2) == entries.Count,
                    "повторный импорт: meta нового снимка полная");
                Check(snap1 != snap2, "повторный импорт: создан новый снимок");

                Console.WriteLine($"  raw_data: было {rawBefore}, после 1-го импорта {rawAfter1}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"FAIL исключение: {ex}");
                fails++;
            }
            finally
            {
                // meta и snapshots удалятся каскадом; raw_data оставляем (тела общие)
                try { await db.DeleteAsync<Domain, string>(domainName); } catch { }
            }

            Console.WriteLine(fails == 0 ? "\nВсе проверки пройдены." : $"\nПровалено проверок: {fails}");
            Environment.Exit(fails == 0 ? 0 : 1);
        }
    }
}