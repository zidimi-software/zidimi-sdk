using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Network;

namespace Zidimi.Windows.Network;

public class ShellNetworkProvider : IShellNetworkProvider
{
    public async Task<IReadOnlyList<NetworkComputerInfo>> GetNetworkComputersAsync()
    {
        return await Task.Run(async () =>
        {
            var computers = new Dictionary<string, NetworkComputerInfo>(StringComparer.OrdinalIgnoreCase);

            // 1. Always include local computer
            var localMachine = Environment.MachineName;
            if (!string.IsNullOrWhiteSpace(localMachine))
            {
                computers[localMachine] = new NetworkComputerInfo(localMachine, $@"\\{localMachine}");
            }

            // 2. Discover computers via NetServerEnum with a strict short timeout
            // Modern Windows disables SMBv1 Computer Browser by default, which causes NetServerEnum to block if not guarded.
            try
            {
                var discoveredServersTask = Task.Run(EnumerateServers);
                try
                {
#if NETFRAMEWORK
                    var completed = await Task.WhenAny(discoveredServersTask, Task.Delay(500));
                    if (completed != discoveredServersTask) throw new TimeoutException();
                    var discoveredServers = await discoveredServersTask;
#else
                    var discoveredServers = await discoveredServersTask.WaitAsync(TimeSpan.FromMilliseconds(500));
#endif
                    foreach (var server in discoveredServers)
                        computers[server.Name] = server;
                }
                catch (TimeoutException)
                {
                    // Modern Windows can leave NetServerEnum blocked when legacy discovery is unavailable.
                    // The native call cannot be force-cancelled safely, so its isolated task is allowed to finish
                    // in the background without mutating the result dictionary owned by this request.
                }
            }
            catch
            {
                // Network discovery might be restricted or turned off by Windows policies
            }

            // 3. Add computer names from connected shares or mapped drives
            try
            {
                foreach (var share in GetConnectedShares())
                {
                    if (share.Path.StartsWith(@"\\"))
                    {
                        var parts = share.Path.TrimStart('\\').Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length > 0 && !computers.ContainsKey(parts[0]))
                        {
                            computers[parts[0]] = new NetworkComputerInfo(parts[0], $@"\\{parts[0]}");
                        }
                    }
                }
            }
            catch
            {
                // Best-effort enrichment
            }

            return (IReadOnlyList<NetworkComputerInfo>)computers.Values.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList();
        });

        static IReadOnlyList<NetworkComputerInfo> EnumerateServers()
        {
            var result = new Dictionary<string, NetworkComputerInfo>(StringComparer.OrdinalIgnoreCase);
            int resumeHandle = 0;
            int ret = NetworkResourceNative.NetServerEnum(
                null,
                100,
                out var bufPtr,
                -1,
                out int entriesRead,
                out _,
                NetworkResourceNative.SV_TYPE_ALL,
                null,
                ref resumeHandle);

            if (ret != NetworkResourceNative.NERR_Success || bufPtr == IntPtr.Zero)
                return [];

            try
            {
                int structSize = Marshal.SizeOf<SERVER_INFO_100>();
                var current = bufPtr;
                for (int i = 0; i < entriesRead; i++)
                {
                    var info = Marshal.PtrToStructure<SERVER_INFO_100>(current);
                    if (!string.IsNullOrWhiteSpace(info.sv100_name))
                    {
                        result[info.sv100_name] = new NetworkComputerInfo(
                            info.sv100_name,
                            $@"\\{info.sv100_name}");
                    }
                    current += structSize;
                }
            }
            finally
            {
                NetworkResourceNative.NetApiBufferFree(bufPtr);
            }

            return result.Values.ToList();
        }
    }

    public async Task<IReadOnlyList<NetworkShareInfo>> GetServerSharesAsync(string serverName)
    {
        if (string.IsNullOrWhiteSpace(serverName)) return [];

        var normalizedServer = serverName.Trim().TrimStart('\\');
        if (string.IsNullOrWhiteSpace(normalizedServer)) return [];

        return await Task.Run(() =>
        {
            var shares = new List<NetworkShareInfo>();

            try
            {
                int resumeHandle = 0;
                int ret = NetworkResourceNative.NetShareEnum(
                    normalizedServer,
                    1,
                    out var bufPtr,
                    -1,
                    out int entriesRead,
                    out _,
                    ref resumeHandle);

                if (ret == NetworkResourceNative.NERR_Success && bufPtr != IntPtr.Zero)
                {
                    try
                    {
                        int structSize = Marshal.SizeOf<SHARE_INFO_1>();
                        var current = bufPtr;
                        for (int i = 0; i < entriesRead; i++)
                        {
                            var info = Marshal.PtrToStructure<SHARE_INFO_1>(current);
                            // STYPE_DISKTREE = 0; ignore hidden admin shares like C$, ADMIN$, IPC$
                            if (info.shi1_type == NetworkResourceNative.STYPE_DISKTREE &&
                                !string.IsNullOrWhiteSpace(info.shi1_netname) &&
                                !info.shi1_netname.EndsWith("$", StringComparison.Ordinal))
                            {
                                shares.Add(new NetworkShareInfo(
                                    info.shi1_netname,
                                    $@"\\{normalizedServer}\{info.shi1_netname}",
                                    info.shi1_remark));
                            }
                            current += structSize;
                        }
                    }
                    finally
                    {
                        NetworkResourceNative.NetApiBufferFree(bufPtr);
                    }
                }
            }
            catch
            {
                // Fallback / inaccessible server
            }

            return (IReadOnlyList<NetworkShareInfo>)shares.OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase).ToList();
        });
    }

    public IReadOnlyList<NetworkShareInfo> GetConnectedShares()
    {
        var shares = new List<NetworkShareInfo>();
        var seenPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        // 1. Mapped drives
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.DriveType == DriveType.Network)
                    {
                        var name = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                            ? drive.Name.TrimEnd('\\')
                            : $"{drive.VolumeLabel} ({drive.Name.TrimEnd('\\')})";

                        if (seenPaths.Add(drive.RootDirectory.FullName))
                        {
                            shares.Add(new NetworkShareInfo(name, drive.RootDirectory.FullName, "Network Drive"));
                        }
                    }
                }
                catch
                {
                    // Inaccessible drive
                }
            }
        }
        catch
        {
            // Ignore drive enumeration errors
        }

        // 2. WNetOpenEnum Connected Resources
        try
        {
            int res = NetworkResourceNative.WNetOpenEnum(
                ResourceScope.Connected,
                ResourceType.Disk,
                ResourceUsage.All,
                IntPtr.Zero,
                out var hEnum);

            if (res == NetworkResourceNative.NO_ERROR && hEnum != IntPtr.Zero)
            {
                try
                {
                    int bufferSize = 16384;
                    var buffer = Marshal.AllocHGlobal(bufferSize);
                    try
                    {
                        int count = -1;
                        int enumRes = NetworkResourceNative.WNetEnumResource(hEnum, ref count, buffer, ref bufferSize);
                        if (enumRes == NetworkResourceNative.NO_ERROR && count > 0)
                        {
                            int structSize = Marshal.SizeOf<NETRESOURCE>();
                            var current = buffer;
                            for (int i = 0; i < count; i++)
                            {
                                var netRes = Marshal.PtrToStructure<NETRESOURCE>(current);
                                var remoteName = netRes.lpRemoteName;
                                var localName = netRes.lpLocalName;
                                if (remoteName is not null
                                    && !string.IsNullOrWhiteSpace(remoteName)
                                    && seenPaths.Add(remoteName))
                                {
                                    var displayName = localName is not null && !string.IsNullOrWhiteSpace(localName)
                                        ? $"{localName} ({remoteName})"
                                        : remoteName;

                                    shares.Add(new NetworkShareInfo(displayName, remoteName, netRes.lpComment));
                                }
                                current += structSize;
                            }
                        }
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(buffer);
                    }
                }
                finally
                {
                    NetworkResourceNative.WNetCloseEnum(hEnum);
                }
            }
        }
        catch
        {
            // Best-effort enumeration
        }

        return shares;
    }
}
