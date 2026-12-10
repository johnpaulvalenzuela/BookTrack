using MySqlConnector;

namespace BookTrack
{
    /// <summary>Reads the totals shown on the dashboard cards.</summary>
    public class DashboardRepository
    {
        public (int Books, int Members, int Borrowed, int Overdue) GetCounts()
        {
            const string sql = "SELECT TotalBooks, TotalMembers, CurrentlyBorrowed, OverdueItems FROM vw_DashboardCounts";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                using (MySqlDataReader r = cmd.ExecuteReader())
                {
                    if (r.Read())
                        return (r.GetInt32(0), r.GetInt32(1), r.GetInt32(2), r.GetInt32(3));
                }
            }
            return (0, 0, 0, 0);
        }
    }
}
