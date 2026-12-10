using MySqlConnector;

namespace BookTrack
{
    internal static class LibraryData
    {
        public const string Members = @"SELECT m.MemberId,m.FullName,COALESCE(m.ContactNo,''),m.MemberType,
            (SELECT COUNT(*) FROM BorrowRecords r WHERE r.MemberId=m.MemberId AND r.ReturnDate IS NULL)
            FROM Members m";
        public const string Loans = @"SELECT RecordId, MemberName, BookTitle, BorrowDate, DueDate,
            ReturnDate, Fine, Status, MemberType, MemberId FROM vw_BorrowDetails";

        public static List<object[]> Read(string sql, params object[] values)
        {
            var rows = new List<object[]>();
            using var connection = DatabaseHelper.GetConnection();
            connection.Open();
            using var command = Command(connection, null, sql, values);
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                var row = new object[reader.FieldCount];
                reader.GetValues(row);
                rows.Add(row);
            }
            return rows;
        }

        public static int Write(string sql, params object[] values)
        {
            using var connection = DatabaseHelper.GetConnection();
            connection.Open();
            using var command = Command(connection, null, sql, values);
            return command.ExecuteNonQuery();
        }

        public static void Log(MySqlConnection connection, MySqlTransaction transaction, string action, string details)
        {
            if (Session.CurrentUser?.Role != "Librarian") return;
            using var command = Command(connection, transaction,
                "INSERT INTO ActivityLog (Username,Action,Details) VALUES (@p0,@p1,@p2)",
                Session.CurrentUser.Username, action, details);
            command.ExecuteNonQuery();
        }

        public static string Changes(string[] labels, object[] oldValues, object[] newValues)
        {
            var changes = new List<string>();
            for (int i = 0; i < labels.Length; i++)
            {
                string before = Convert.ToString(oldValues[i]) ?? "";
                string after = Convert.ToString(newValues[i]) ?? "";
                if (before != after) changes.Add(labels[i] + ": " + before + " → " + after);
            }
            return string.Join("; ", changes);
        }

        public static int UpdateMember(int id, string name, string contact, string type)
        {
            using var connection = DatabaseHelper.GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            using var query = Command(connection, transaction,
                "SELECT FullName,COALESCE(ContactNo,''),MemberType FROM Members WHERE MemberId=@p0 FOR UPDATE", id);
            object[] before = new object[3];
            using (var reader = query.ExecuteReader())
            {
                if (!reader.Read()) return 0;
                reader.GetValues(before);
            }
            using var command = Command(connection, transaction,
                @"UPDATE Members m SET FullName=@p0,ContactNo=@p1,MemberType=@p2
                  WHERE MemberId=@p3 AND (MemberType=@p2 OR NOT EXISTS
                  (SELECT 1 FROM BorrowRecords r WHERE r.MemberId=m.MemberId AND r.ReturnDate IS NULL))",
                name, contact, type, id);
            int count = command.ExecuteNonQuery();
            string changes = Changes(new[] { "Name", "Contact", "Type" }, before, new object[] { name, contact, type });
            if (count > 0 && changes.Length > 0) Log(connection, transaction, "Update member", "Member #" + id + " — " + changes);
            transaction.Commit();
            return count;
        }

        public static int WriteActivity(string sql, string action, string details, params object[] values)
        {
            using var connection = DatabaseHelper.GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            using var command = Command(connection, transaction, sql, values);
            int count = command.ExecuteNonQuery();
            if (count > 0) Log(connection, transaction, action, details);
            transaction.Commit();
            return count;
        }

        public static MySqlCommand Command(MySqlConnection connection, MySqlTransaction transaction,
            string sql, params object[] values)
        {
            var command = new MySqlCommand(sql, connection, transaction);
            for (int i = 0; i < values.Length; i++)
                command.Parameters.AddWithValue("@p" + i, values[i] ?? DBNull.Value);
            return command;
        }

        public static void Run(Action action)
        {
            try { action(); }
            catch (BusinessRuleException ex) { MessageBox.Show(ex.Message, "BookTrack"); }
            catch (MySqlException ex)
            {
                string message = ex.Number switch
                {
                    1062 => "That username already exists.",
                    1451 => "This record has borrowing history and cannot be deleted.",
                    _ => "Database operation failed (MySQL " + ex.Number + ")."
                };
                MessageBox.Show(message, "BookTrack");
            }
        }

        public static bool Confirm(string message)
        {
            return MessageBox.Show(message, "BookTrack", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
        }

        public static string Date(object value)
        {
            return value is DateTime date ? date.ToString("yyyy-MM-dd") : "";
        }

        public static string Money(decimal value)
        {
            return "₱" + value.ToString("N2");
        }
    }

    internal sealed class RecordChoice
    {
        public object[] Values { get; }
        private readonly string label;

        public RecordChoice(object[] values, string label)
        {
            Values = values;
            this.label = label;
        }

        public override string ToString() { return label; }
    }
}
