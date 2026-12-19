using Npgsql;
public record RawData : IDBRecord<RawData, byte[]>
{
    public required byte[] Hash {get;set;}
    public required byte[] Data {get;set;}
    public string Encoding {get;set;} = "raw";     // 'raw' или 'br'

    public void AddValues(NpgsqlCommand cmd)
    {
        cmd.Parameters.AddWithValue(Hash);
        cmd.Parameters.AddWithValue(Data);
        cmd.Parameters.AddWithValue(Encoding);
    }
    public static List<string> GetHeaders()
    {
        return new List<string>(){"hash", "data", "encoding"};
    }

    public static int ValuesCount() => 3;
    public static string TableName() => "raw_data";
    public static string PrimaryKeyPG() => "hash";
    public byte[] PrimaryKey() => Hash;
    public static RawData FromReader(NpgsqlDataReader reader)
    {
        return new RawData()
        {
            Hash = reader.GetFieldValue<byte[]>(reader.GetOrdinal("hash")),
            Data = reader.GetFieldValue<byte[]>(reader.GetOrdinal("data")),
            Encoding = reader.GetString(reader.GetOrdinal("encoding"))
        };
    }
}