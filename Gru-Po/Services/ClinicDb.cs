using MySqlConnector;

namespace gru_po.Services
{
    public class ClinicDb
    {
        private readonly string? _connectionString;

        public ClinicDb(IConfiguration configuration)
        {
            var conn = configuration.GetConnectionString("DefaultConnection");
            _connectionString = IsConfigured(conn) ? conn : null;
        }

        public static bool IsConfigured(string? connectionString) =>
            !string.IsNullOrWhiteSpace(connectionString)
            && !connectionString.Contains("YOUR_MYSQL_PASSWORD", StringComparison.OrdinalIgnoreCase);

        public bool IsEnabled => _connectionString != null;

        public MySqlConnection OpenConnection()
        {
            if (!IsEnabled)
                throw new InvalidOperationException("Database connection string 'DefaultConnection' is not configured.");

            var conn = new MySqlConnection(_connectionString);
            conn.Open();
            return conn;
        }
    }
}
