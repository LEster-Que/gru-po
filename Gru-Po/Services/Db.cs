using System.Data.Common;
using MySqlConnector;

namespace gru_po.Services
{
    // Small helper around MySQL. Every store uses it, so the SQL plumbing lives in one place.
    // Each call opens a connection, runs the SQL with parameters (never string-joined values,
    // which prevents SQL injection) and closes the connection again.
    public class Db
    {
        private readonly string _connectionString;

        public Db(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Missing ConnectionStrings:DefaultConnection in appsettings.json.");
        }

        public DbSession Open()
        {
            var connection = new MySqlConnection(_connectionString);
            connection.Open();
            return new DbSession(connection);
        }

        public List<T> Query<T>(string sql, Func<DbDataReader, T> map, params (string Name, object? Value)[] args)
        {
            using var session = Open();
            return session.Query(sql, map, args);
        }

        public int Execute(string sql, params (string Name, object? Value)[] args)
        {
            using var session = Open();
            return session.Execute(sql, args);
        }

        // INSERT, returns the new AUTO_INCREMENT id
        public long Insert(string sql, params (string Name, object? Value)[] args)
        {
            using var session = Open();
            return session.Insert(sql, args);
        }

        public bool Exists(string sql, params (string Name, object? Value)[] args) =>
            Query(sql, _ => true, args).Count > 0;

        // Runs several statements as one unit: all of them happen, or none do.
        public T InTransaction<T>(Func<DbSession, T> work)
        {
            using var session = Open();
            session.Begin();
            try
            {
                var result = work(session);
                session.Commit();
                return result;
            }
            catch
            {
                session.Rollback();
                throw;
            }
        }

        // Called once at startup so a wrong connection string or a missing schema fails loudly and clearly
        public void CheckConnection()
        {
            Query("SELECT COUNT(*) FROM users", r => r.GetInt64(0));
        }
    }

    public class DbSession : IDisposable
    {
        private readonly MySqlConnection _connection;
        private MySqlTransaction? _transaction;

        public DbSession(MySqlConnection connection) => _connection = connection;

        public void Begin() => _transaction = _connection.BeginTransaction();
        public void Commit() => _transaction?.Commit();
        public void Rollback() => _transaction?.Rollback();

        public List<T> Query<T>(string sql, Func<DbDataReader, T> map, params (string Name, object? Value)[] args)
        {
            using var command = CreateCommand(sql, args);
            using var reader = command.ExecuteReader();
            var rows = new List<T>();
            while (reader.Read()) rows.Add(map(reader));
            return rows;
        }

        public int Execute(string sql, params (string Name, object? Value)[] args)
        {
            using var command = CreateCommand(sql, args);
            return command.ExecuteNonQuery();
        }

        public long Insert(string sql, params (string Name, object? Value)[] args)
        {
            using var command = CreateCommand(sql, args);
            command.ExecuteNonQuery();
            return command.LastInsertedId;
        }

        private MySqlCommand CreateCommand(string sql, (string Name, object? Value)[] args)
        {
            var command = new MySqlCommand(sql, _connection, _transaction);
            foreach (var (name, value) in args)
                command.Parameters.AddWithValue(name, value ?? DBNull.Value);
            return command;
        }

        public void Dispose()
        {
            _transaction?.Dispose();
            _connection.Dispose();
        }
    }

    // Reading a column by its name, with null handling
    public static class DbReaderExtensions
    {
        public static T Get<T>(this DbDataReader r, string column) =>
            r.GetFieldValue<T>(r.GetOrdinal(column));

        public static string? GetStringOrNull(this DbDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : r.GetString(i);
        }

        public static int? GetIntOrNull(this DbDataReader r, string column)
        {
            var i = r.GetOrdinal(column);
            return r.IsDBNull(i) ? null : r.GetFieldValue<int>(i);
        }

        // ENUM columns come back as text ("Pending"), turn them into the C# enum
        public static TEnum GetEnum<TEnum>(this DbDataReader r, string column) where TEnum : struct, Enum =>
            Enum.Parse<TEnum>(r.GetString(r.GetOrdinal(column)));
    }
}