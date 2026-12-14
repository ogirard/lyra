using System.Security.Cryptography;
using System.Text;

namespace Lyra.Core.Remote;

/// <summary>
/// The secret key of the phone remote. The QR code holds it. Without it, the remote server refuses
/// each phone.
/// </summary>
public static class RemoteKey
{
    /// <summary>Makes a new random key: 128 bits, as 22 URL-safe characters.</summary>
    public static string New() =>
        Convert
            .ToBase64String(RandomNumberGenerator.GetBytes(16))
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    /// <summary>Compares in constant time, so the time of a reply tells nothing about the key.</summary>
    public static bool Matches(string expected, string? given)
    {
        if (expected.Length == 0 || given is null)
        {
            return false;
        }
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(given)
        );
    }

    /// <summary>The address in the QR code. The key is in the fragment, so no request sends it.</summary>
    public static string Url(string host, int port, string key) => $"http://{host}:{port}/#k={key}";
}
