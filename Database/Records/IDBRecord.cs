using Npgsql;

interface IDBRecord<TRecord, TKey> 
    where TRecord : IDBRecord<TRecord, TKey>
{
    public abstract void AddValues(NpgsqlCommand cmd);
    public static abstract List<string> GetHeaders();
    public static abstract int ValuesCount();
    public static abstract string TableName();
    public static abstract string PrimaryKeyPG();
    public abstract TKey PrimaryKey();
    public static abstract TRecord FromReader(NpgsqlDataReader reader);
}