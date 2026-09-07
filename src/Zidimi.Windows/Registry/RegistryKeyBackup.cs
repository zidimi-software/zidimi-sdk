using Microsoft.Win32;

namespace Zidimi.Windows.Registry;

/// <summary>Lossless recursive snapshot of a registry key tree.</summary>
public sealed record RegistryKeyBackup(
    RegistryHive Hive,
    RegistryView View,
    string SubKeyPath,
    IReadOnlyList<RegistryValueBackup> Values,
    IReadOnlyList<RegistryKeyBackup> SubKeys);
