using System.Security.Cryptography;
using EventBooking.Business.Interfaces;

namespace EventBooking.Business.Services;

public sealed class BookingReferenceGenerator : IBookingReferenceGenerator
{
    // No 0/O or 1/I, so references are easy to read out at the venue.
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    private const int RandomLength = 6;

    /// <summary>EB-yyMMdd-XXXXXX, e.g. EB-261208-K4X9QA (32^6 ≈ 1 billion possibilities per day).</summary>
    public string Generate(DateTime utcNow) =>
        $"EB-{utcNow:yyMMdd}-{RandomNumberGenerator.GetString(Alphabet, RandomLength)}";
}
