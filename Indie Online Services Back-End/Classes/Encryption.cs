namespace Indie_Online_Services_Back_End.Classes
{
    public class Encryption
    {
        public static string HandlePasswordEncryp(string password)
        {
            return BCrypt.Net.BCrypt.HashPassword(password, workFactor: 12);
        }

        public static bool HandleIsValidPassword(string hash, string password)
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
    }
}
