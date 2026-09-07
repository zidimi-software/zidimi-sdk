namespace Zidimi.Windows.InstalledApplications;

public sealed record InstalledApplication(
    string Id,
    string DisplayName,
    string? DisplayVersion,
    string? Publisher,
    string? InstallLocation,
    string? UninstallCommand,
    string? QuietUninstallCommand,
    string? DisplayIcon,
    long EstimatedSizeBytes,
    string? InstallDate,
    InstalledApplicationType Type,
    bool IsSystemComponent);
