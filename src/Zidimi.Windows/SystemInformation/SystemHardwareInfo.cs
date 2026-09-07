namespace Zidimi.Windows.SystemInformation;

public sealed record SystemHardwareInfo(
    string ProcessorName,
    int PhysicalCores,
    int LogicalProcessors,
    ulong TotalMemoryBytes,
    string OperatingSystemDescription,
    string OperatingSystemVersion,
    string OperatingSystemBuild,
    string OperatingSystemArchitecture,
    string MachineName,
    string UserName,
    string GraphicsAdapterName,
    TimeSpan SystemUptime);
