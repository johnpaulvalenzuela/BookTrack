namespace BookTrack
{
    /// <summary>
    /// Thrown when input is invalid or a business rule is broken
    /// (for example: empty title, duplicate book, deleting a book that was borrowed).
    /// The forms catch it and show the message to the user.
    /// </summary>
    public class BusinessRuleException : Exception
    {
        public BusinessRuleException(string message) : base(message)
        {
        }
    }
}
