using MySqlConnector;

namespace BookTrack
{
    internal abstract class LoanRules
    {
        public abstract int Limit { get; }
        public abstract int Period { get; }
        public abstract decimal FinePerDay { get; }

        public decimal ComputeFine(DateTime due, DateTime returned)
        {
            return Math.Max(0, (returned.Date - due.Date).Days) * FinePerDay;
        }

        public static LoanRules For(string type)
        {
            if (type == "Faculty") return new FacultyRules();
            return new StudentRules();
        }

        private sealed class StudentRules : LoanRules
        {
            public override int Limit => 3;
            public override int Period => 7;
            public override decimal FinePerDay => 5;
        }

        private sealed class FacultyRules : LoanRules
        {
            public override int Limit => 5;
            public override int Period => 14;
            public override decimal FinePerDay => 2;
        }
    }

    internal static class LoanService
    {
        public static void Borrow(int memberId, int bookId, DateTime date)
        {
            using var connection = DatabaseHelper.GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction(System.Data.IsolationLevel.ReadCommitted);

            using var member = LibraryData.Command(connection, transaction,
                "SELECT MemberType FROM Members WHERE MemberId=@p0 FOR UPDATE", memberId);
            if (member.ExecuteScalar() is not string type)
                throw new BusinessRuleException("This member no longer exists.");

            LoanRules rules = LoanRules.For(type);
            using var count = LibraryData.Command(connection, transaction,
                "SELECT COUNT(*) FROM BorrowRecords WHERE MemberId=@p0 AND ReturnDate IS NULL", memberId);
            if (Convert.ToInt32(count.ExecuteScalar()) >= rules.Limit)
                throw new BusinessRuleException("This member has reached their borrowing limit.");

            using var stock = LibraryData.Command(connection, transaction,
                "UPDATE Books SET CopiesAvailable=CopiesAvailable-1 WHERE BookId=@p0 AND CopiesAvailable>0", bookId);
            if (stock.ExecuteNonQuery() != 1)
                throw new BusinessRuleException("No copies of this book are available.");

            using var insert = LibraryData.Command(connection, transaction,
                @"INSERT INTO BorrowRecords (MemberId,BookId,BorrowDate,DueDate)
                  VALUES (@p0,@p1,@p2,@p3)", memberId, bookId, date.Date, date.Date.AddDays(rules.Period));
            insert.ExecuteNonQuery();
            LibraryData.Log(connection, transaction, "Borrow book", "Member #" + memberId + ", book #" + bookId);
            transaction.Commit();
        }

        public static decimal Return(int recordId, DateTime date)
        {
            using var connection = DatabaseHelper.GetConnection();
            connection.Open();
            using var transaction = connection.BeginTransaction();
            using var query = LibraryData.Command(connection, transaction,
                @"SELECT r.BookId,r.BorrowDate,r.DueDate,m.MemberType FROM BorrowRecords r
                  JOIN Members m ON m.MemberId=r.MemberId
                  WHERE r.RecordId=@p0 AND r.ReturnDate IS NULL FOR UPDATE", recordId);
            int bookId;
            decimal fine;
            using (var reader = query.ExecuteReader())
            {
                if (!reader.Read()) throw new BusinessRuleException("This loan has already been returned or is missing.");
                bookId = reader.GetInt32(0);
                if (date.Date < reader.GetDateTime(1).Date)
                    throw new BusinessRuleException("Return date cannot be before the borrow date.");
                fine = LoanRules.For(reader.GetString(3)).ComputeFine(reader.GetDateTime(2), date);
            }

            using var update = LibraryData.Command(connection, transaction,
                "UPDATE BorrowRecords SET ReturnDate=@p0,Fine=@p1 WHERE RecordId=@p2", date.Date, fine, recordId);
            update.ExecuteNonQuery();
            using var stock = LibraryData.Command(connection, transaction,
                "UPDATE Books SET CopiesAvailable=CopiesAvailable+1 WHERE BookId=@p0", bookId);
            stock.ExecuteNonQuery();
            LibraryData.Log(connection, transaction, "Return book", "Loan #" + recordId + ", book #" + bookId);
            transaction.Commit();
            return fine;
        }
    }
}
