namespace EventBooking.Mobile.Helpers;

public static class Plural
{
    /// <summary>"1 seat", "3 seats".</summary>
    public static string Of(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";
}
