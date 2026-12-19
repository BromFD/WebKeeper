using Npgsql;

public record Domain : IDBRecord<Domain, string>
{
    public required string DomainName {get;set;}
    public required string MainUrl {get;set;}

    public void AddValues(NpgsqlCommand cmd)
    {
        cmd.Parameters.AddWithValue(DomainName);
        cmd.Parameters.AddWithValue(MainUrl);
    }

    public static List<string> GetHeaders()
    {
        return new List<string>(){"domain", "main_url"};
    }

    public static int ValuesCount() => 2;
    public static string TableName() => "domain";
    public static string PrimaryKeyPG() => "domain";
    public string PrimaryKey() => DomainName;
    public static Domain FromReader(NpgsqlDataReader reader)
    {
        return new Domain()
        {
            DomainName = reader.GetString(reader.GetOrdinal("domain")),
            MainUrl = reader.GetString(reader.GetOrdinal("main_url"))
        };
    }
}