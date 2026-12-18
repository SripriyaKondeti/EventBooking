using System.Security.Cryptography;

namespace EventBooking.Business.Auth;

/// <summary>
/// Temporary passwords that an administrator reads out or types to a user, e.g. "Kq7m-Xp4r-Tz9w".
/// Characters that are easy to confuse (0/O, 1/l/I) are left out.
/// </summary>
public static class TemporaryPassword
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789";
    private const int Groups = 3;
    private const int GroupLength = 4;

    public static string Create()
    {
        var groups = new string[Groups];
        for (var g = 0; g < Groups; g++)
        {
            var chars = new char[GroupLength];
            for (var i = 0; i < GroupLength; i++)
                chars[i] = Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)];
            groups[g] = new string(chars);
        }

        return string.Join('-', groups);
    }
}
