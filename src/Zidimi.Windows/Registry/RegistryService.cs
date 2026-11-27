using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Win32;

namespace Zidimi.Windows.Registry;

/// <summary>
/// Typed Windows Registry service with explicit 32/64-bit view selection and
/// lossless JSON backup for common registry value kinds.
/// </summary>
public sealed class RegistryService : IRegistryService
{
    private static readonly JsonSerializerOptions BackupJsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public RegistryReadResult<string> ReadString(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        RegistryView view = RegistryView.Default)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKeyPath, writable: false);

            if (key is null)
            {
                return RegistryReadResult<string>.Success(
                    value: null,
                    valueExists: false);
            }

            var value = key.GetValue(
                valueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames);

            return RegistryReadResult<string>.Success(
                value?.ToString(),
                valueExists: value is not null);
        }
        catch (Exception exception) when (IsRegistryException(exception))
        {
            return RegistryReadResult<string>.Failure(exception);
        }
    }

    public RegistryReadResult<int> ReadDword(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        RegistryView view = RegistryView.Default)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKeyPath, writable: false);

            if (key is null)
            {
                return RegistryReadResult<int>.Success(
                    value: default,
                    valueExists: false);
            }

            var rawValue = key.GetValue(
                valueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames);

            if (rawValue is null)
            {
                return RegistryReadResult<int>.Success(
                    value: default,
                    valueExists: false);
            }

            if (rawValue is int intValue)
            {
                return RegistryReadResult<int>.Success(
                    intValue,
                    valueExists: true);
            }

            if (int.TryParse(rawValue.ToString(), out var parsedValue))
            {
                return RegistryReadResult<int>.Success(
                    parsedValue,
                    valueExists: true);
            }

            return RegistryReadResult<int>.Failure(
                new InvalidDataException(
                    $"Registry value '{valueName}' is not a valid DWORD."));
        }
        catch (Exception exception) when (IsRegistryException(exception))
        {
            return RegistryReadResult<int>.Failure(exception);
        }
    }

    public RegistryOperationResult SetString(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        string value,
        RegistryView view = RegistryView.Default)
        => ExecuteWrite(
            hive,
            view,
            subKeyPath,
            key => key.SetValue(
                valueName,
                value,
                RegistryValueKind.String));

    public RegistryOperationResult SetDword(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        int value,
        RegistryView view = RegistryView.Default)
        => ExecuteWrite(
            hive,
            view,
            subKeyPath,
            key => key.SetValue(
                valueName,
                value,
                RegistryValueKind.DWord));

    public RegistryOperationResult DeleteValue(
        RegistryHive hive,
        string subKeyPath,
        string valueName,
        RegistryView view = RegistryView.Default)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKeyPath, writable: true);

            if (key is null)
            {
                return RegistryOperationResult.Success();
            }

            key.DeleteValue(valueName, throwOnMissingValue: false);
            return RegistryOperationResult.Success();
        }
        catch (Exception exception) when (IsRegistryException(exception))
        {
            return RegistryOperationResult.Failure(exception);
        }
    }

    public RegistryOperationResult DeleteSubKeyTree(
        RegistryHive hive,
        string subKeyPath,
        RegistryView view = RegistryView.Default)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            baseKey.DeleteSubKeyTree(
                subKeyPath,
                throwOnMissingSubKey: false);

            return RegistryOperationResult.Success();
        }
        catch (Exception exception) when (IsRegistryException(exception))
        {
            return RegistryOperationResult.Failure(exception);
        }
    }

    public async Task<RegistryOperationResult> BackupKeyToJsonAsync(
        RegistryHive hive,
        string subKeyPath,
        string outputJsonPath,
        RegistryView view = RegistryView.Default,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.OpenSubKey(subKeyPath, writable: false);

            if (key is null)
            {
                return RegistryOperationResult.Failure(
                    new KeyNotFoundException($"Registry key '{hive}\\{subKeyPath}' was not found."));
            }

            var backup = BackupKeyRecursive(
                hive,
                view,
                subKeyPath,
                key,
                cancellationToken,
                depth: 0);

            var directory = Path.GetDirectoryName(outputJsonPath);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            var tempPath = outputJsonPath + ".tmp." + Guid.NewGuid().ToString("N");
            try
            {
#if NETFRAMEWORK
                using (var stream = new FileStream(
#else
                await using (var stream = new FileStream(
#endif
                    tempPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize: 4096,
                    useAsync: true))
                {
                    await JsonSerializer.SerializeAsync(
                        stream,
                        backup,
                        BackupJsonOptions,
                        cancellationToken).ConfigureAwait(false);
                    await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
                }

#if NETFRAMEWORK
                if (File.Exists(outputJsonPath)) File.Delete(outputJsonPath);
                File.Move(tempPath, outputJsonPath);
#else
                File.Move(tempPath, outputJsonPath, overwrite: true);
#endif
            }
            finally
            {
                if (File.Exists(tempPath))
                    File.Delete(tempPath);
            }

            return RegistryOperationResult.Success();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception) when (
            IsRegistryException(exception)
            || exception is IOException
            || exception is NotSupportedException
            || exception is InvalidOperationException)
        {
            return RegistryOperationResult.Failure(exception);
        }
    }

    private static RegistryKeyBackup BackupKeyRecursive(
        RegistryHive hive,
        RegistryView view,
        string subKeyPath,
        RegistryKey key,
        CancellationToken cancellationToken,
        int depth)
    {
        const int maxDepth = 256;
        if (depth > maxDepth)
            throw new InvalidOperationException($"Registry backup exceeded the maximum depth of {maxDepth}.");

        cancellationToken.ThrowIfCancellationRequested();

        var values = new List<RegistryValueBackup>();
        foreach (var valueName in key.GetValueNames())
        {
            cancellationToken.ThrowIfCancellationRequested();
            var kind = key.GetValueKind(valueName);
            var rawValue = key.GetValue(
                valueName,
                defaultValue: null,
                RegistryValueOptions.DoNotExpandEnvironmentNames);
            values.Add(CreateBackupValue(valueName, kind, rawValue));
        }

        var subKeys = new List<RegistryKeyBackup>();
        foreach (var childName in key.GetSubKeyNames())
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var child = key.OpenSubKey(childName, writable: false);
            if (child is null)
                throw new IOException($"Registry subkey '{subKeyPath}\\{childName}' disappeared during backup.");

            var childPath = string.IsNullOrEmpty(subKeyPath) ? childName : $"{subKeyPath}\\{childName}";
            subKeys.Add(BackupKeyRecursive(hive, view, childPath, child, cancellationToken, depth + 1));
        }

        return new RegistryKeyBackup(hive, view, subKeyPath, values, subKeys);
    }

    private static RegistryOperationResult ExecuteWrite(
        RegistryHive hive,
        RegistryView view,
        string subKeyPath,
        Action<RegistryKey> writeAction)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var key = baseKey.CreateSubKey(
                subKeyPath,
                writable: true);

            writeAction(key);
            return RegistryOperationResult.Success();
        }
        catch (Exception exception) when (IsRegistryException(exception))
        {
            return RegistryOperationResult.Failure(exception);
        }
    }

    private static RegistryValueBackup CreateBackupValue(
        string name,
        RegistryValueKind kind,
        object? rawValue)
        => kind switch
        {
            RegistryValueKind.String or RegistryValueKind.ExpandString
                => new RegistryValueBackup(
                    name,
                    kind,
                    StringValue: rawValue as string),

            RegistryValueKind.MultiString
                => new RegistryValueBackup(
                    name,
                    kind,
                    MultiStringValue: rawValue as string[]),

            RegistryValueKind.Binary
                => new RegistryValueBackup(
                    name,
                    kind,
                    BinaryValue: rawValue as byte[]),

            RegistryValueKind.None when rawValue is byte[] untypedBytes
                => new RegistryValueBackup(
                    name,
                    kind,
                    BinaryValue: untypedBytes),

            RegistryValueKind.DWord
                => new RegistryValueBackup(
                    name,
                    kind,
                    NumericValue: rawValue is int dword
                        ? (uint)dword
                        : null),

            RegistryValueKind.QWord
                => new RegistryValueBackup(
                    name,
                    kind,
                    NumericValue: rawValue is long qword
                        ? qword
                        : null),

            _
                => new RegistryValueBackup(
                    name,
                    kind,
                    StringValue: rawValue?.ToString())
        };

    private static bool IsRegistryException(Exception exception)
        => exception is UnauthorizedAccessException
            or System.Security.SecurityException
            or IOException
            or ArgumentException;
}
