using System.Security.Cryptography;
using System.Text;

namespace BookTrack
{
    /// <summary>Business rules for logging in.</summary>
    public class AuthService
    {
        private readonly UserRepository _users = new UserRepository();

        /// <summary>
        /// SHA-256 as lowercase hex. This matches SHA2('text', 256) used in booktrack.sql.
        /// </summary>
        public static string HashPassword(string password)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                return Convert.ToHexString(bytes).ToLowerInvariant();
            }
        }

        /// <summary>Returns the logged-in User, or null if the credentials are wrong.</summary>
        public User Login(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrEmpty(password))
                throw new BusinessRuleException("Please enter your username and password.");

            return _users.Authenticate(username.Trim(), HashPassword(password));
        }
    }
}
