using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace snowcoreBlog.Backend.Shared.Core.Utilities;

/// <summary>
/// Hex-encoded SHA-256 hashing for opaque token material. Used to derive
/// server-side storage keys from bearer tokens so the raw secret never lands
/// in storage (e.g. refresh-token records in Redis).
/// </summary>
public static class TokenHasher
{
    public static string Sha256Hex(string value)
    {
        var maxDecodedLength = Encoding.UTF8.GetMaxByteCount(value.Length);
        byte[]? rented = null;
        try
        {
            Span<byte> bytes = maxDecodedLength <= 512
                ? stackalloc byte[maxDecodedLength]
                : (rented = ArrayPool<byte>.Shared.Rent(maxDecodedLength));

            var written = Encoding.UTF8.GetBytes(value, bytes);
            var hash = SHA256.HashData(bytes[..written]);

            return Convert.ToHexString(hash).ToLowerInvariant();
        }
        finally
        {
            if (rented is not default(byte[]))
                ArrayPool<byte>.Shared.Return(rented, clearArray: true);
        }
    }
}
