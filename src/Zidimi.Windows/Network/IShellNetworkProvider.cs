namespace Zidimi.Windows.Network;

public sealed record NetworkShareInfo(string Name, string Path, string? Comment);

public sealed record NetworkComputerInfo(string Name, string FullPath);

public interface IShellNetworkProvider
{
    Task<IReadOnlyList<NetworkComputerInfo>> GetNetworkComputersAsync();
    Task<IReadOnlyList<NetworkShareInfo>> GetServerSharesAsync(string serverName);
    IReadOnlyList<NetworkShareInfo> GetConnectedShares();
}
