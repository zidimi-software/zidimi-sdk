using System.Security.Cryptography;
using Zidimi.Core.Helpers;

namespace Zidimi.Core.Tests;

public sealed class HashHelperTests
{
    [Fact]
    public async Task QuickHeaderMd5_HashesExactlyRequestedHeader()
    {
        string path = Path.Combine(Path.GetTempPath(), $"zidimi-hash-{Guid.NewGuid():N}.bin");
        byte[] data = Enumerable.Range(0, 8192).Select(i => (byte)(i % 251)).ToArray();
        await File.WriteAllBytesAsync(path, data, TestContext.Current.CancellationToken);

        try
        {
            string actual = await HashHelper.ComputeQuickHeaderMd5Async(path, 4096, TestContext.Current.CancellationToken);
            string expected = Convert.ToHexString(MD5.HashData(data.AsSpan(0, 4096))).ToLowerInvariant();
            Assert.Equal(expected, actual);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
