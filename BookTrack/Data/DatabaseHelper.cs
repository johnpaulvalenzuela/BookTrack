using MySqlConnector;

namespace BookTrack
{
    /// <summary>
    /// The only place that knows how to reach MySQL.
    /// If your MySQL password or port is different, change ConnectionString here.
    /// </summary>
    public static class DatabaseHelper
    {
        private const string ConnectionString =
            "Server=localhost;Port=3306;Database=booktrack_db;Uid=booktrack_app;Pwd=YOUR_MYSQL_PASSWORD;";

        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(ConnectionString);
        }

        /// <summary>
        /// Tries to open a connection. Returns false (and the reason) instead of crashing.
        /// </summary>
        public static bool TestConnection(out string error)
        {
            try
            {
                using (MySqlConnection conn = GetConnection())
                {
                    conn.Open();
                }
                error = null;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
    }
}
