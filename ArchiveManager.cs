using System.Text.Json;

class ArchiveManager
{
    private DatabaseManager _dbm;
    private AvifEncoder _encoder;

    public ArchiveManager()
    {
        _dbm = new DatabaseManager();
        _encoder = new AvifEncoder();
    }

    public async Task<Guid> ImportAsync(string outDir, string domainName, string mainUrl)
{
    await _dbm.AddIfNotExistAsync<Domain, string>(new Domain { DomainName = domainName, MainUrl = mainUrl });

    var snap = new Snapshot { Id = Guid.NewGuid(), Domain = domainName };
    await _dbm.AddAsync<Snapshot, Guid>(snap);

    var entries = JsonSerializer.Deserialize<List<IndexEntry>>(
        await File.ReadAllTextAsync(Path.Combine(outDir, "index.json")))!;

    foreach (var e in entries)
    {
        byte[]? hash = null;
        if (e.BodyFile is not null)
        {
            hash = Convert.FromHexString(e.BodyFile);
            if (!await _dbm.ExistsAsync<RawData, byte[]>(hash))
            {
                var bytes = await File.ReadAllBytesAsync(Path.Combine(outDir, "bodies", e.BodyFile));
                byte[] data = bytes; string enc = "raw";

                if (_encoder.TryEncode(e.ContentType, bytes) is { } avif)
                    (data, enc) = (avif, "avif");
                else if (ShouldCompress(e.ContentType))
                    (data, enc) = (Compressor.Brotli(bytes), "br");

                await _dbm.AddIfNotExistAsync<RawData, byte[]>(
                    new RawData { Hash = hash, Data = data, Encoding = enc });
            }
        }
        await _dbm.AddAsync<Meta, Guid>(new Meta
        {
            Id = Guid.NewGuid(), SnapshotId = snap.Id, Seq = e.Seq, Url = e.Url,
            Method = e.Method, Status = e.Status, ResourceType = e.Type,
            ContentType = e.ContentType ?? "application/octet-stream",
            Headers = e.Headers.GetRawText(), Hash = hash
        });
    }

    snap.Status = "done";
    await _dbm.UpdateAsync<Snapshot, Guid>(snap);
    return snap.Id;
}

    static bool ShouldCompress(string? ct) =>
        ct is not null && (ct.StartsWith("text/") || ct.Contains("json") || ct.Contains("javascript")
                        || ct.Contains("svg") || ct.Contains("xml"));
}