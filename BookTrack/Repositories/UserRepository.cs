using MySqlConnector;

namespace BookTrack
{
    /// <summary>All SQL for the Users table.</summary>
    public class UserRepository
    {
        /// <summary>
        /// Returns the matching user, or null if the username/password hash is wrong.
        /// </summary>
        public User Authenticate(string username, string passwordHash)
        {
            const string sql = @"SELECT UserId, Username, Role
                                 FROM Users
                                 WHERE Username = @username AND PasswordHash = @hash
                                 LIMIT 1";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@username", username);
                    cmd.Parameters.AddWithValue("@hash", passwordHash);

                    using (MySqlDataReader r = cmd.ExecuteReader())
                    {
                        if (!r.Read())
                            return null;

                        return User.Create(r.GetInt32(0), r.GetString(1), r.GetString(2));
                    }
                }
            }
        }
    }
}
