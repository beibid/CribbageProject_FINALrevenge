namespace cribbage_Royale_PROYECTO.Session
{
    public static class CurrentSession
    {

        public enum SessionKind
        {
            None,
            Registered,
            Guest
        }
        public static SessionKind Kind { get; private set; }

        public static string Username { get; private set; }

        public static string Email { get; private set; }

        public static string SessionToken { get; private set; }

        public static void StartRegisteredSession(string username, string email, string sessionToken)
        {
            Kind = SessionKind.Registered;
            Username = username;
            Email = email;
            SessionToken = sessionToken;
        }

        public static void StartGuestSession(string displayName, string sessionToken)
        {
            Kind = SessionKind.Guest;
            Username = displayName;
            Email = string.Empty;
            SessionToken = sessionToken;
        }

        public static void EndSession()
        {
            Kind = SessionKind.None;
            Username = string.Empty;
            Email = string.Empty;
            SessionToken = string.Empty;
        }

        public static bool IsGuest()
        {
            return Kind == SessionKind.Guest;
        }
    }
}