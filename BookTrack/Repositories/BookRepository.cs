using MySqlConnector;

namespace BookTrack
{
    /// <summary>All SQL for the Books table. Forms never write SQL themselves.</summary>
    public class BookRepository
    {
        public List<Book> GetAll()
        {
            return Query("SELECT BookId, Title, Author, Category, CopiesAvailable FROM Books ORDER BY Title", null);
        }

        public List<Book> Search(string keyword)
        {
            const string sql = @"SELECT BookId, Title, Author, Category, CopiesAvailable
                                 FROM Books
                                 WHERE Title LIKE @kw OR Author LIKE @kw OR Category LIKE @kw
                                 ORDER BY Title";
            return Query(sql, "%" + keyword + "%");
        }

        public int Add(Book book)
        {
            const string sql = @"INSERT INTO Books (Title, Author, Category, CopiesAvailable)
                                 VALUES (@title, @author, @category, @copies)";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using var transaction = conn.BeginTransaction();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Transaction = transaction;
                    AddBookParameters(cmd, book);
                    cmd.ExecuteNonQuery();
                    LibraryData.Log(conn, transaction, "Add book", "Book #" + cmd.LastInsertedId + ": " + book.Title);
                    transaction.Commit();
                    return (int)cmd.LastInsertedId;
                }
            }
        }

        /// <summary>Returns how many rows were updated (0 = the book no longer exists).</summary>
        public int Update(Book book)
        {
            const string sql = @"UPDATE Books
                                 SET Title = @title, Author = @author,
                                     Category = @category, CopiesAvailable = @copies
                                 WHERE BookId = @id";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using var transaction = conn.BeginTransaction();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Transaction = transaction;
                    AddBookParameters(cmd, book);
                    cmd.Parameters.AddWithValue("@id", book.BookId);
                    object[] before = new object[4];
                    using (var lookup = LibraryData.Command(conn, transaction,
                        "SELECT Title,Author,COALESCE(Category,''),CopiesAvailable FROM Books WHERE BookId=@p0 FOR UPDATE", book.BookId))
                    using (var reader = lookup.ExecuteReader())
                    {
                        if (!reader.Read()) return 0;
                        reader.GetValues(before);
                    }
                    int changed = cmd.ExecuteNonQuery();
                    string changes = LibraryData.Changes(new[] { "Title", "Author", "Category", "Copies available" }, before,
                        new object[] { book.Title, book.Author, book.Category, book.CopiesAvailable });
                    if (changed > 0 && changes.Length > 0)
                        LibraryData.Log(conn, transaction, "Update book", "Book #" + book.BookId + " — " + changes);
                    transaction.Commit();
                    return changed;
                }
            }
        }

        /// <summary>Returns how many rows were deleted (0 = the book no longer exists).</summary>
        public int Delete(int bookId)
        {
            const string sql = "DELETE FROM Books WHERE BookId = @id";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", bookId);
                    return cmd.ExecuteNonQuery();
                }
            }
        }

        public bool HasBorrowRecords(int bookId)
        {
            const string sql = "SELECT COUNT(*) FROM BorrowRecords WHERE BookId = @id";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", bookId);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        /// <summary>True if another book with the same title already exists.</summary>
        public bool Exists(string title, string author, int excludeBookId)
        {
            const string sql = @"SELECT COUNT(*) FROM Books
                                 WHERE LOWER(TRIM(Title)) = LOWER(TRIM(@title))
                                   AND BookId <> @id";

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@title", title);
                    cmd.Parameters.AddWithValue("@id", excludeBookId);
                    return Convert.ToInt32(cmd.ExecuteScalar()) > 0;
                }
            }
        }

        // ---------- private helpers ----------

        private static void AddBookParameters(MySqlCommand cmd, Book book)
        {
            cmd.Parameters.AddWithValue("@title", book.Title);
            cmd.Parameters.AddWithValue("@author", book.Author);
            cmd.Parameters.AddWithValue("@category",
                string.IsNullOrEmpty(book.Category) ? (object)DBNull.Value : book.Category);
            cmd.Parameters.AddWithValue("@copies", book.CopiesAvailable);
        }

        private static List<Book> Query(string sql, string keyword)
        {
            List<Book> books = new List<Book>();

            using (MySqlConnection conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                {
                    if (keyword != null)
                        cmd.Parameters.AddWithValue("@kw", keyword);

                    using (MySqlDataReader r = cmd.ExecuteReader())
                    {
                        int iId = r.GetOrdinal("BookId");
                        int iTitle = r.GetOrdinal("Title");
                        int iAuthor = r.GetOrdinal("Author");
                        int iCategory = r.GetOrdinal("Category");
                        int iCopies = r.GetOrdinal("CopiesAvailable");

                        while (r.Read())
                        {
                            books.Add(new Book(
                                r.GetInt32(iId),
                                r.GetString(iTitle),
                                r.GetString(iAuthor),
                                r.IsDBNull(iCategory) ? "" : r.GetString(iCategory),
                                r.GetInt32(iCopies)));
                        }
                    }
                }
            }
            return books;
        }
    }
}
