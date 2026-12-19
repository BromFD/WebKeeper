using Npgsql;
using System.IO.Compression;

class DatabaseManager
{
    private readonly IConfiguration _configuration;
    private readonly NpgsqlDataSource _db;
    private readonly NpgsqlCommandBuilder _builder;

    public DatabaseManager()
    {
        _configuration = new ConfigurationBuilder()
        .SetBasePath(AppContext.BaseDirectory)
        .AddJsonFile("appsettings.json", optional: false)
        .AddEnvironmentVariables()
        .Build();
        _db = NpgsqlDataSource.Create(_configuration.GetConnectionString("WK")!);
        _builder = new NpgsqlCommandBuilder();
    }

    private string Quote(string injected) => _builder.QuoteIdentifier(injected); 
    private string QuoteList(IEnumerable<string> injected) => string.Join(", ", injected.Select(Quote));
    private static string InjectValues(int values, int startValue = 1)
    {
        return string.Join(
            
            ", ",
            (
                from i in Enumerable.Range(startValue, values)
                select $"${i}"
            ).ToArray()
        );
    }

    public async Task<TKey> AddAsync<TRecord, TKey>(TRecord record)
        where TRecord : IDBRecord<TRecord, TKey>
    {
        string table = TRecord.TableName();
        int count = TRecord.ValuesCount();
        string pkpg = TRecord.PrimaryKeyPG();
        await using var cmd = _db.CreateCommand(
        $"INSERT INTO {Quote(table)} ({QuoteList(TRecord.GetHeaders())})" 
        + $"VALUES ({InjectValues(count)}) "
        + $"RETURNING {Quote(pkpg)}");
        record.AddValues(cmd);
        return (TKey)(await cmd.ExecuteScalarAsync())!;
    }

        public async Task<bool> AddIfNotExistAsync<TRecord, TKey>(TRecord record)
        where TRecord : IDBRecord<TRecord, TKey>
    {
        string table = TRecord.TableName();
        int count = TRecord.ValuesCount();
        string pkpg = TRecord.PrimaryKeyPG();
        await using var cmd = _db.CreateCommand(
        $"INSERT INTO {Quote(table)} ({QuoteList(TRecord.GetHeaders())})" 
        + $"VALUES ({InjectValues(count)}) "
        + "ON CONFLICT DO NOTHING");
        record.AddValues(cmd);
        return await cmd.ExecuteNonQueryAsync() > 0;;
    }

    public async Task<TRecord?> GetAsync<TRecord, TKey>(TKey id)
        where TRecord : IDBRecord<TRecord, TKey>
    {
        string table = TRecord.TableName();
        string pkpg = TRecord.PrimaryKeyPG();
        await using var cmd = _db.CreateCommand(
        $"SELECT * FROM {Quote(table)} "
        +  $"WHERE {Quote(pkpg)} = $1");
        cmd.Parameters.AddWithValue(id!);
        await using var reader = await cmd.ExecuteReaderAsync();
        return await reader.ReadAsync() 
        ? TRecord.FromReader(reader)
        : default;
    }

    public async Task<List<TRecord>> GetAllAsync<TRecord, TKey>()
        where TRecord : IDBRecord<TRecord, TKey>
    {
        string table = TRecord.TableName();
        string pkpg = TRecord.PrimaryKeyPG();
        await using var cmd = _db.CreateCommand(
        $"SELECT * FROM {Quote(table)} " 
        + $"ORDER BY {Quote(pkpg)}");
        await using var reader = await cmd.ExecuteReaderAsync();
        var result = new List<TRecord>();
        while (await reader.ReadAsync())
        {
            result.Add(TRecord.FromReader(reader));
        } 
        return result;
    }

    public async Task<bool> UpdateAsync<TRecord, TKey>(TRecord record)
        where TRecord : IDBRecord<TRecord, TKey>
    {
        string table = TRecord.TableName();
        string pkpg = TRecord.PrimaryKeyPG();
        int count = TRecord.ValuesCount();
        TKey pk = record.PrimaryKey();
        await using var cmd = _db.CreateCommand(
        $"UPDATE {Quote(table)} "
        + $"SET ({QuoteList(TRecord.GetHeaders())}) = ({InjectValues(count)}) "
        + $"WHERE {Quote(pkpg)} = ${count + 1}");
        record.AddValues(cmd);
        cmd.Parameters.AddWithValue(pk!);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteAsync<TRecord, TKey>(TKey id)
        where TRecord : IDBRecord<TRecord, TKey>
    {
        string table = TRecord.TableName();
        string pkpg = TRecord.PrimaryKeyPG();
        await using var cmd = _db.CreateCommand(
        $"DELETE FROM {Quote(table)} "
        + $"WHERE {Quote(pkpg)} = $1");
        cmd.Parameters.AddWithValue(id!);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> ExistsAsync<TRecord, TKey>(TKey id)
    where TRecord : IDBRecord<TRecord, TKey>
    {
        await using var cmd = _db.CreateCommand(
            $"SELECT 1 FROM {Quote(TRecord.TableName())} WHERE {Quote(TRecord.PrimaryKeyPG())} = $1");
        cmd.Parameters.AddWithValue(id!);
        return await cmd.ExecuteScalarAsync() is not null;
    }
}