using System.Management;
using System.Runtime.InteropServices;
using Zidimi.Windows.Memory;

namespace Zidimi.Windows.SystemInformation;

public sealed class SystemHardwareInfoProvider : ISystemHardwareInfoProvider
{
    private readonly IMemoryService _memoryService;

    public SystemHardwareInfoProvider(IMemoryService memoryService) => _memoryService = memoryService;

    public SystemHardwareInfo GetHardwareInfo()
    {
        var memoryStatus = _memoryService.GetStatus();

        return new SystemHardwareInfo(
            ProcessorName: ReadFirstWmiValue("SELECT Name FROM Win32_Processor", "Name")
                ?? Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")
                ?? "Unknown CPU",
            PhysicalCores: ReadWmiInt32Sum("SELECT NumberOfCores FROM Win32_Processor", "NumberOfCores")
                ?? Environment.ProcessorCount,
            LogicalProcessors: Environment.ProcessorCount,
            TotalMemoryBytes: memoryStatus.TotalPhysicalBytes,
            OperatingSystemDescription: RuntimeInformation.OSDescription,
            OperatingSystemVersion: Environment.OSVersion.VersionString,
            OperatingSystemBuild: Environment.OSVersion.Version.Build.ToString(),
            OperatingSystemArchitecture: RuntimeInformation.OSArchitecture.ToString(),
            MachineName: Environment.MachineName,
            UserName: Environment.UserName,
            GraphicsAdapterName: ReadFirstWmiValue("SELECT Name FROM Win32_VideoController", "Name")
                ?? "Standard Graphics Adapter",
#if NETFRAMEWORK
            SystemUptime: TimeSpan.FromMilliseconds((uint)Environment.TickCount));
#else
            SystemUptime: TimeSpan.FromMilliseconds(Environment.TickCount64));
#endif
    }

    private static string? ReadFirstWmiValue(string query, string propertyName)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();
            foreach (var item in results)
            {
                var value = item[propertyName]?.ToString();
                if (value is not null && !string.IsNullOrWhiteSpace(value)) return value.Trim();
            }
        }
        catch (ManagementException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (COMException) { return null; }

        return null;
    }

    private static int? ReadWmiInt32Sum(string query, string propertyName)
    {
        try
        {
            using var searcher = new ManagementObjectSearcher(query);
            using var results = searcher.Get();
            int total = 0;
            bool found = false;

            foreach (var item in results)
            {
                if (!int.TryParse(item[propertyName]?.ToString(), out int value) || value <= 0) continue;
                checked { total += value; }
                found = true;
            }

            return found ? total : null;
        }
        catch (ManagementException) { return null; }
        catch (UnauthorizedAccessException) { return null; }
        catch (COMException) { return null; }
        catch (OverflowException) { return null; }
    }
}
