namespace BookTrack
{
    /// <summary>
    /// Remembers who is currently logged in while the program is running.
    /// </summary>
    public static class Session
    {
        public static User CurrentUser { get; set; }

        public static bool IsLoggedIn
        {
            get { return CurrentUser != null; }
        }

        public static void Logout()
        {
            CurrentUser = null;
        }
    }
}
