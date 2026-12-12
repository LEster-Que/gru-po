using MySqlConnector;

namespace gru_po.Services
{
    public class ClinicDb
    {
        private readonly string? _connectionString;

        public ClinicDb(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
        }

        public bool IsEnabled => !string.IsNullOrWhiteSpace(_connectionString);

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
