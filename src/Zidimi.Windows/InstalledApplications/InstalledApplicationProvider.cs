using Microsoft.Win32;

namespace Zidimi.Windows.InstalledApplications;

/// <summary>
/// Reads registered Win32/MSI applications from the logical 32-bit and 64-bit
/// uninstall registry views. Physical Wow6432Node paths are intentionally not hard-coded.
/// </summary>
public sealed class InstalledApplicationProvider : IInstalledApplicationProvider
{
    private const string UninstallPath =
        @"Software\Microsoft\Windows\CurrentVersion\Uninstall";

    public IReadOnlyList<InstalledApplication> GetInstalledApplications(
        bool includeSystemComponents = false)
    {
        var applications = new Dictionary<string, InstalledApplication>(
            StringComparer.OrdinalIgnoreCase);

        Scan(
            RegistryHive.CurrentUser,
            RegistryView.Registry64,
            includeSystemComponents,
            applications);

        Scan(
            RegistryHive.CurrentUser,
            RegistryView.Registry32,
            includeSystemComponents,
            applications);

        Scan(
            RegistryHive.LocalMachine,
            RegistryView.Registry64,
            includeSystemComponents,
            applications);

        Scan(
            RegistryHive.LocalMachine,
            RegistryView.Registry32,
            includeSystemComponents,
            applications);

        return applications.Values
            .OrderBy(application => application.DisplayName)
            .ToArray();
    }

    private static void Scan(
        RegistryHive hive,
        RegistryView view,
        bool includeSystemComponents,
        IDictionary<string, InstalledApplication> applications)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var uninstallKey = baseKey.OpenSubKey(UninstallPath, writable: false);

            if (uninstallKey is null)
            {
                return;
            }

            foreach (var subKeyName in uninstallKey.GetSubKeyNames())
            {
                try
                {
                    using var applicationKey = uninstallKey.OpenSubKey(
                        subKeyName,
                        writable: false);

                    if (applicationKey is null)
                    {
                        continue;
                    }

                    var displayName = ReadString(applicationKey, "DisplayName");
                    if (displayName is null || string.IsNullOrWhiteSpace(displayName))
                    {
                        continue;
                    }

                    var isSystemComponent =
                        ReadInt32(applicationKey, "SystemComponent") == 1;

                    if (isSystemComponent && !includeSystemComponents)
                    {
                        continue;
                    }

                    var uninstallCommand = ReadString(
                        applicationKey,
                        "UninstallString");

                    var quietUninstallCommand = ReadString(
                        applicationKey,
                        "QuietUninstallString");

                    if (string.IsNullOrWhiteSpace(uninstallCommand)
                        && string.IsNullOrWhiteSpace(quietUninstallCommand))
                    {
                        continue;
                    }

                    var estimatedSizeKilobytes =
                        ReadInt32(applicationKey, "EstimatedSize") ?? 0;

                    var isMsi =
                        ReadInt32(applicationKey, "WindowsInstaller") == 1
                        || uninstallCommand?.Contains(
                            "msiexec",
                            StringComparison.OrdinalIgnoreCase) == true;

                    var id = $"{hive}:{view}:{subKeyName}";

                    applications[id] = new InstalledApplication(
                        Id: id,
                        DisplayName: displayName.Trim(),
                        DisplayVersion: ReadString(applicationKey, "DisplayVersion"),
                        Publisher: ReadString(applicationKey, "Publisher"),
                        InstallLocation: ReadString(applicationKey, "InstallLocation"),
                        UninstallCommand: uninstallCommand,
                        QuietUninstallCommand: quietUninstallCommand,
                        DisplayIcon: ReadString(applicationKey, "DisplayIcon"),
                        EstimatedSizeBytes: (long)estimatedSizeKilobytes * 1024L,
                        InstallDate: ReadString(applicationKey, "InstallDate"),
                        Type: isMsi
                            ? InstalledApplicationType.Msi
                            : InstalledApplicationType.Desktop,
                        IsSystemComponent: isSystemComponent);
                }
                catch (Exception exception) when (
                    exception is UnauthorizedAccessException
                    or System.Security.SecurityException
                    or IOException)
                {
                    // A single malformed/inaccessible registration must not abort discovery.
                }
            }
        }
        catch (Exception exception) when (
            exception is UnauthorizedAccessException
            or System.Security.SecurityException
            or IOException)
        {
            // A registry view may be unavailable on the current OS/process architecture.
        }
    }

    private static string? ReadString(RegistryKey key, string valueName)
        => key.GetValue(
            valueName,
            defaultValue: null,
            RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString();

    private static int? ReadInt32(RegistryKey key, string valueName)
    {
        var value = key.GetValue(
            valueName,
            defaultValue: null,
            RegistryValueOptions.DoNotExpandEnvironmentNames);

        return value switch
        {
            int intValue => intValue,
            long longValue when longValue is >= int.MinValue and <= int.MaxValue
                => (int)longValue,
            _ when int.TryParse(value?.ToString(), out var parsed)
                => parsed,
            _ => null
        };
    }
}
