using Microsoft.Win32;

namespace Zidimi.Windows.Registry;

public sealed record RegistryValueBackup(
    string Name,
    RegistryValueKind Kind,
    string? StringValue = null,
    string[]? MultiStringValue = null,
    byte[]? BinaryValue = null,
    long? NumericValue = null);
