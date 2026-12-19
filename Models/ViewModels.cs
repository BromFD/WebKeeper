using System.Globalization;

namespace WebKeeper.Models;

// ViewModel = «что именно нужно показать на этой странице». Не таблица БД, а удобная для HTML форма данных.
public class DomainRowViewModel
{
    public string Name { get; set; } = "";
    public DateTime? LastSnapshotAt { get; set; }
    public int SnapshotCount { get; set; }
    public long StoredBytes { get; set; }     // сколько реально лежит на диске / в БД
    public long OriginalBytes { get; set; }   // сколько было бы без дедупликации и сжатия
    public List<int> Ticks { get; set; } = new(); // высоты штрихов 0..100, по одному на снимок
}

public class DashboardViewModel
{
    public List<DomainRowViewModel> Domains { get; set; } = new();
    public int SnapshotCount => Domains.Sum(d => d.SnapshotCount);
    public long StoredBytes => Domains.Sum(d => d.StoredBytes);
    public long OriginalBytes => Domains.Sum(d => d.OriginalBytes);
}

public class SnapshotViewModel
{
    public Guid Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "done"; // done | running | failed (как в таблице snapshots)
    public int EntryCount { get; set; }          // записей в index.json
    public int UniqueBodies { get; set; }        // уникальных тел
    public long StoredBytes { get; set; }
    public long OriginalBytes { get; set; }

    public int StoredPercent => OriginalBytes == 0 ? 0 : (int)(StoredBytes * 100 / OriginalBytes);
    public string StatusLabel => Status switch
    {
        "done" => "Готов",
        "running" => "Идёт сохранение",
        _ => "Ошибка"
    };
}

public class DomainDetailsViewModel
{
    public string Name { get; set; } = "";
    public string MainUrl { get; set; } = "";
    public List<SnapshotViewModel> Snapshots { get; set; } = new();
}

// Мелкие помощники форматирования, чтобы не писать логику внутри .cshtml
public static class Format
{
    static readonly CultureInfo Ru = new("ru-RU");

    public static string Bytes(long b)
    {
        string[] units = { "Б", "КБ", "МБ", "ГБ", "ТБ" };
        double v = b; int i = 0;
        while (v >= 1024 && i < units.Length - 1) { v /= 1024; i++; }
        return v.ToString(i == 0 ? "0" : "0.#", Ru) + " " + units[i];
    }

    public static string Date(DateTime? d) =>
        d is null ? "нет снимков" : d.Value.ToString("d MMM yyyy, HH:mm", Ru);

    // Plural(5, "сайт", "сайта", "сайтов") -> "сайтов"
    public static string Plural(int n, string one, string few, string many)
    {
        n = Math.Abs(n) % 100;
        int n1 = n % 10;
        if (n > 10 && n < 20) return many;
        if (n1 > 1 && n1 < 5) return few;
        if (n1 == 1) return one;
        return many;
    }
}

// ВРЕМЕННЫЕ данные, чтобы интерфейс открывался без БД. Когда подключите свою логику — удалите этот класс.
public static class FakeData
{
    static readonly string[] Names =
    {
        "backrooms.fandom.com", "docs.python.org", "example.com",
        "habr.com", "wiki.archlinux.org", "news.ycombinator.com"
    };

    public static List<DomainRowViewModel> Domains()
    {
        var rnd = new Random(7);
        return Names.Select(n =>
        {
            int count = rnd.Next(3, 40);
            long original = rnd.NextInt64(80, 900) * 1024 * 1024;
            return new DomainRowViewModel
            {
                Name = n,
                SnapshotCount = count,
                OriginalBytes = original,
                StoredBytes = original * rnd.Next(18, 45) / 100,
                LastSnapshotAt = DateTime.Now.AddHours(-rnd.Next(2, 400)),
                Ticks = Enumerable.Range(0, Math.Min(count, 60)).Select(_ => rnd.Next(15, 100)).ToList()
            };
        }).ToList();
    }

    public static DomainDetailsViewModel Details(string name)
    {
        var rnd = new Random(name.Length);
        var snaps = Enumerable.Range(0, 6).Select(i =>
        {
            long original = rnd.NextInt64(60, 400) * 1024 * 1024;
            int entries = rnd.Next(120, 900);
            return new SnapshotViewModel
            {
                Id = Guid.NewGuid(),
                CreatedAt = DateTime.Now.AddDays(-i * 3).AddHours(-rnd.Next(0, 10)),
                Status = i == 0 ? "running" : i == 2 ? "failed" : "done",
                EntryCount = entries,
                UniqueBodies = entries * rnd.Next(40, 80) / 100,
                OriginalBytes = original,
                StoredBytes = original * rnd.Next(15, 50) / 100
            };
        }).ToList();
        return new DomainDetailsViewModel { Name = name, MainUrl = $"https://{name}/", Snapshots = snaps };
    }
}

