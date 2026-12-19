using Npgsql;
using NpgsqlTypes;

public record Meta : IDBRecord<Meta, Guid>
{
    public required Guid Id {get;set;}
    public required Guid SnapshotId {get;set;}
    public required int Seq {get;set;}
    public required string Url {get;set;}
    public string Method {get;set;} = "GET";
    public required int Status {get;set;}
    public required string ResourceType {get;set;}
    public string ContentType {get;set;} = "application/octet-stream";
    public string Headers {get;set;} = "{}";       // JSON-строка
    public byte[]? Hash {get;set;}                 // null у редиректов и пустых ответов

    public void AddValues(NpgsqlCommand cmd)
    {
        cmd.Parameters.AddWithValue(Id);
        cmd.Parameters.AddWithValue(SnapshotId);
        cmd.Parameters.AddWithValue(Seq);
        cmd.Parameters.AddWithValue(Url);
        cmd.Parameters.AddWithValue(Method);
        cmd.Parameters.AddWithValue(Status);
        cmd.Parameters.AddWithValue(ResourceType);
        cmd.Parameters.AddWithValue(ContentType);
        cmd.Parameters.Add(new NpgsqlParameter
        {
            Value = Headers,
            NpgsqlDbType = NpgsqlDbType.Jsonb
        });
        cmd.Parameters.Add(new NpgsqlParameter
        {
            Value = (object?)Hash ?? DBNull.Value,
            NpgsqlDbType = NpgsqlDbType.Bytea
        });
    }

    public static List<string> GetHeaders()
    {
        return new List<string>()
        {
            "id", "snapshot_id", "seq", "url", "method", "status",
            "resource_type", "content_type", "headers", "hash"
        };
    }

    public static int ValuesCount() => 10;
    public static string TableName() => "meta";
    public static string PrimaryKeyPG() => "id";
    public Guid PrimaryKey() => Id;

    public static Meta FromReader(NpgsqlDataReader reader)
    {
        int hashOrd = reader.GetOrdinal("hash");
        return new Meta()
        {
            Id = reader.GetGuid(reader.GetOrdinal("id")),
            SnapshotId = reader.GetGuid(reader.GetOrdinal("snapshot_id")),
            Seq = reader.GetInt32(reader.GetOrdinal("seq")),
            Url = reader.GetString(reader.GetOrdinal("url")),
            Method = reader.GetString(reader.GetOrdinal("method")),
            Status = reader.GetInt32(reader.GetOrdinal("status")),
            ResourceType = reader.GetString(reader.GetOrdinal("resource_type")),
            ContentType = reader.GetString(reader.GetOrdinal("content_type")),
            Headers = reader.GetString(reader.GetOrdinal("headers")),
            Hash = reader.IsDBNull(hashOrd) ? null : reader.GetFieldValue<byte[]>(hashOrd)
        };
    }
}