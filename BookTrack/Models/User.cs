namespace BookTrack
{
    /// <summary>
    /// Base class for staff who log in. Subclasses decide what each role may do
    /// (polymorphism: same method, different behavior).
    /// </summary>
    public abstract class User
    {
        private readonly int _userId;
        private readonly string _username;

        protected User(int userId, string username)
        {
            _userId = userId;
            _username = username;
        }

        public int UserId
        {
            get { return _userId; }
        }

        public string Username
        {
            get { return _username; }
        }

        public abstract string Role { get; }

        public abstract bool CanDeleteRecords();

        public abstract bool CanManageStaff();

        /// <summary>
        /// Builds the correct subclass from the Role text stored in the database.
        /// </summary>
        public static User Create(int userId, string username, string role)
        {
            if (string.Equals(role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                return new AdminUser(userId, username);
            }
            return new LibrarianUser(userId, username);
        }
    }

    public class AdminUser : User
    {
        public AdminUser(int userId, string username) : base(userId, username)
        {
        }

        public override string Role
        {
            get { return "Admin"; }
        }

        public override bool CanDeleteRecords()
        {
            return true;
        }

        public override bool CanManageStaff()
        {
            return true;
        }
    }

    public class LibrarianUser : User
    {
        public LibrarianUser(int userId, string username) : base(userId, username)
        {
        }

        public override string Role
        {
            get { return "Librarian"; }
        }

        public override bool CanDeleteRecords()
        {
            return false;
        }

        public override bool CanManageStaff()
        {
            return false;
        }
    }
}
