using System.Security.Cryptography;
using System.Text;

namespace Zidimi.Core.Helpers;

/// <summary>Cryptographic hashing utilities for checksums and duplicate detection.</summary>
public static class HashHelper
{
    public static string ComputeSha256(string input)
        => ComputeSha256(Encoding.UTF8.GetBytes(input));

    public static string ComputeSha256(ReadOnlySpan<byte> data)
    {
#if NETFRAMEWORK
        using var sha = SHA256.Create();
        return ToLowerHex(sha.ComputeHash(data.ToArray()));
#else
        return Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
#endif
    }

    public static async Task<string> ComputeFileSha256Async(string filePath, CancellationToken cancellationToken = default)
    {
#if NETFRAMEWORK
        using var stream = OpenRead(filePath);
        using var sha = SHA256.Create();
        cancellationToken.ThrowIfCancellationRequested();
        var hash = sha.ComputeHash(stream);
        await Task.CompletedTask.ConfigureAwait(false);
        return ToLowerHex(hash);
#else
        await using var stream = OpenRead(filePath);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
#endif
    }

    public static async Task<string> ComputeFileMd5Async(string filePath, CancellationToken cancellationToken = default)
    {
#if NETFRAMEWORK
        using var stream = OpenRead(filePath);
        using var md5 = MD5.Create();
        cancellationToken.ThrowIfCancellationRequested();
        var hash = md5.ComputeHash(stream);
        await Task.CompletedTask.ConfigureAwait(false);
        return ToLowerHex(hash);
#else
        await using var stream = OpenRead(filePath);
        var hash = await MD5.HashDataAsync(stream, cancellationToken).ConfigureAwait(false);
        return Convert.ToHexString(hash).ToLowerInvariant();
#endif
    }

    public static async Task<string> ComputeQuickHeaderMd5Async(
        string filePath,
        int headerBytes = 4096,
        CancellationToken cancellationToken = default)
    {
        if (headerBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(headerBytes), "headerBytes must be positive.");

#if NETFRAMEWORK
        using var stream = OpenRead(filePath, Math.Min(headerBytes, 81920));
        var buffer = new byte[headerBytes];
        int totalRead = 0;
        while (totalRead < buffer.Length)
        {
            int read = await stream.ReadAsync(buffer, totalRead, buffer.Length - totalRead, cancellationToken).ConfigureAwait(false);
            if (read == 0) break;
            totalRead += read;
        }

        using var md5 = MD5.Create();
        return ToLowerHex(md5.ComputeHash(buffer, 0, totalRead));
#else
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
#endif
    }

#if NETFRAMEWORK
    private static string ToLowerHex(byte[] bytes)
        => BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
#endif

    private static FileStream OpenRead(string filePath, int bufferSize = 81920)
        => new(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize, useAsync: true);
}
