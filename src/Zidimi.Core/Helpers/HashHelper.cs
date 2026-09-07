using System.Security.Cryptography;
using System.Text;

namespace Zidimi.Core.Helpers;

/// <summary>Cryptographic hashing utilities for checksums and duplicate detection.</summary>
public static class HashHelper
{
    public static string ComputeSha256(string input)
        => ComputeSha256(Encoding.UTF8.GetBytes(input));

    public static string ComputeSha256(ReadOnlySpan<byte> data)
        => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    public static async Task<string> ComputeFileSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static async Task<string> ComputeFileMd5Async(string filePath, CancellationToken cancellationToken = default)
    {
        await using var stream = OpenRead(filePath);
        var hash = await MD5.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    public static async Task<string> ComputeQuickHeaderMd5Async(
        string filePath,
        int headerBytes = 4096,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(headerBytes);
        await using var stream = OpenRead(filePath, Math.Min(headerBytes, 81920));

        var buffer = new byte[headerBytes];
        int totalRead = 0;
        while (totalRead < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer.AsMemory(totalRead), cancellationToken).ConfigureAwait(false);
            if (read == 0) break;
            totalRead += read;
        }

        var hash = MD5.HashData(buffer.AsSpan(0, totalRead));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static FileStream OpenRead(string filePath, int bufferSize = 81920)
        => new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, useAsync: true);
}
