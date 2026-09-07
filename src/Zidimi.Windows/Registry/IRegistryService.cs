using Microsoft.Win32;

namespace Zidimi.Windows.Registry;

public interface IRegistryService
{
    RegistryReadResult<string> ReadString(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        RegistryView view = RegistryView.Default);

    RegistryReadResult<int> ReadDword(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        RegistryView view = RegistryView.Default);

    RegistryOperationResult SetString(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        string value,
        RegistryView view = RegistryView.Default);

    RegistryOperationResult SetDword(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        int value,
        RegistryView view = RegistryView.Default);

    RegistryOperationResult DeleteValue(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        RegistryView view = RegistryView.Default);

    RegistryOperationResult DeleteSubKeyTree(
        RegistryHive hive,
        string subKeyPath,
        RegistryView view = RegistryView.Default);

    Task<RegistryOperationResult> BackupKeyToJsonAsync(
        RegistryHive hive,
        string subKeyPath,
        string outputJsonPath,
        RegistryView view = RegistryView.Default,
        CancellationToken cancellationToken = default);
}
