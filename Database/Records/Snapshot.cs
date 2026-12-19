using Npgsql;

public record Snapshot : IDBRecord<Snapshot, Guid>
{
    public required Guid Id {get;set;}
    public required string Domain {get;set;}
    public DateTimeOffset StartedAt {get;set;} = DateTimeOffset.UtcNow;
    public string Status {get;set;} = "running";   // running / done / failed

    public void AddValues(NpgsqlCommand cmd)
    {
        cmd.Parameters.AddWithValue(Id);
        cmd.Parameters.AddWithValue(Domain);
        cmd.Parameters.AddWithValue(StartedAt);
        cmd.Parameters.AddWithValue(Status);
    }

    public static List<string> GetHeaders()
    {
        return new List<string>(){"id", "domain", "started_at", "status"};
    }

    public static int ValuesCount() => 4;
    public static string TableName() => "snapshots";
    public static string PrimaryKeyPG() => "id";
    public Guid PrimaryKey() => Id;

    public static Snapshot FromReader(NpgsqlDataReader reader)
    {
        return new Snapshot()
        {
            Id = reader.GetGuid(reader.GetOrdinal("id")),
            Domain = reader.GetString(reader.GetOrdinal("domain")),
            StartedAt = reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal("started_at")),
            Status = reader.GetString(reader.GetOrdinal("status"))
        };
    }
}