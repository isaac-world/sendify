using System.Security.Cryptography;
using System.Text;

namespace Sendify.Domain.Services;

public static class SecureCompare
{
    public static bool Equals(string left, string right)
    {
        var leftBytes = Encoding.UTF8.GetBytes(left);
        var rightBytes = Encoding.UTF8.GetBytes(right);
        var length = Math.Max(leftBytes.Length, rightBytes.Length);
        if (length == 0)
        {
            return leftBytes.Length == rightBytes.Length;
        }

        var paddedLeft = new byte[length];
        var paddedRight = new byte[length];
        leftBytes.AsSpan(0, Math.Min(leftBytes.Length, length)).CopyTo(paddedLeft);
        rightBytes.AsSpan(0, Math.Min(rightBytes.Length, length)).CopyTo(paddedRight);
        var bytesMatch = CryptographicOperations.FixedTimeEquals(paddedLeft, paddedRight);
        return leftBytes.Length == rightBytes.Length && bytesMatch;
    }
}
