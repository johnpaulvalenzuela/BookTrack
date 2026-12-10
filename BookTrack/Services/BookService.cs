namespace BookTrack
{
    /// <summary>
    /// Business rules for books. The form calls this class, and this class calls
    /// the repository, so no rules or SQL live inside button click handlers.
    /// </summary>
    public class BookService
    {
        private readonly BookRepository _books = new BookRepository();

        public List<Book> GetAll()
        {
            return _books.GetAll();
        }

        public List<Book> Search(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
                return _books.GetAll();
            return _books.Search(keyword.Trim());
        }

        public void Add(string title, string author, string category, int copies)
        {
            ValidateInput(author, copies);
            Book book = new Book(title, author, category, copies);   // validates the input

            if (_books.Exists(book.Title, book.Author, 0))
                throw new BusinessRuleException("This book title already exists. Select the existing book to update its copies.");

            _books.Add(book);
        }

        public void Update(int bookId, string title, string author, string category, int copies)
        {
            ValidateInput(author, copies);
            if (bookId <= 0)
                throw new BusinessRuleException("Select a book from the list first.");

            Book book = new Book(bookId, title, author, category, copies);

            if (_books.Exists(book.Title, book.Author, bookId))
                throw new BusinessRuleException("Another book with this title already exists.");

            if (_books.Update(book) == 0)
                throw new BusinessRuleException("This book no longer exists. Click Show All to refresh the list.");
        }

        private static void ValidateInput(string author, int copies)
        {
            if (string.IsNullOrWhiteSpace(author) || !author.Any(char.IsLetter))
                throw new BusinessRuleException("Enter an author name with at least one letter.");
            if (copies < 0 || copies > 1000)
                throw new BusinessRuleException("Enter a whole number from 0 to 1000 for available copies.");
        }

        public void Delete(int bookId)
        {
            if (Session.CurrentUser == null || !Session.CurrentUser.CanDeleteRecords())
                throw new BusinessRuleException("Only an Admin can delete books.");

            if (bookId <= 0)
                throw new BusinessRuleException("Select a book from the list first.");

            if (_books.HasBorrowRecords(bookId))
                throw new BusinessRuleException("This book has borrow records and cannot be deleted.");

            if (_books.Delete(bookId) == 0)
                throw new BusinessRuleException("This book no longer exists. Click Show All to refresh the list.");
        }
    }
}
