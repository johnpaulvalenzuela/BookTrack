namespace BookTrack
{
    /// <summary>
    /// A library book. Fields are private and every property validates its value,
    /// so an invalid Book object can never be created.
    /// </summary>
    public class Book
    {
        private int _bookId;
        private string _title;
        private string _author;
        private string _category;
        private int _copiesAvailable;

        /// <summary>Constructor for a NEW book (no ID yet).</summary>
        public Book(string title, string author, string category, int copiesAvailable)
            : this(0, title, author, category, copiesAvailable)
        {
        }

        /// <summary>Constructor for a book loaded from the database.</summary>
        public Book(int bookId, string title, string author, string category, int copiesAvailable)
        {
            BookId = bookId;
            Title = title;
            Author = author;
            Category = category;
            CopiesAvailable = copiesAvailable;
        }

        public int BookId
        {
            get { return _bookId; }
            private set { _bookId = value; }
        }

        public string Title
        {
            get { return _title; }
            set
            {
                string v = (value ?? "").Trim();
                if (v.Length == 0)
                    throw new BusinessRuleException("Title is required.");
                if (v.Length > 150)
                    throw new BusinessRuleException("Title must be 150 characters or fewer.");
                _title = v;
            }
        }

        public string Author
        {
            get { return _author; }
            set
            {
                string v = (value ?? "").Trim();
                if (v.Length == 0)
                    throw new BusinessRuleException("Author is required.");
                if (v.Length > 100)
                    throw new BusinessRuleException("Author must be 100 characters or fewer.");
                _author = v;
            }
        }

        public string Category
        {
            get { return _category; }
            set
            {
                string v = (value ?? "").Trim();
                if (v.Length > 50)
                    throw new BusinessRuleException("Category must be 50 characters or fewer.");
                _category = v;
            }
        }

        public int CopiesAvailable
        {
            get { return _copiesAvailable; }
            set
            {
                if (value < 0)
                    throw new BusinessRuleException("Copies cannot be negative.");
                _copiesAvailable = value;
            }
        }

        public bool IsAvailable()
        {
            return _copiesAvailable > 0;
        }

        /// <summary>Takes one copy off the shelf (used by the Borrow feature).</summary>
        public void Borrow()
        {
            if (!IsAvailable())
                throw new BusinessRuleException("No copies of this book are available.");
            _copiesAvailable--;
        }

        /// <summary>Puts one copy back on the shelf (used by the Return feature).</summary>
        public void ReturnCopy()
        {
            _copiesAvailable++;
        }
    }
}
