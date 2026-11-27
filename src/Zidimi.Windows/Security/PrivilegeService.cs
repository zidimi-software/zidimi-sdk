using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Zidimi.Windows.Interop.Processes;
using Zidimi.Windows.Interop.Security;

namespace Zidimi.Windows.Security;

public sealed class PrivilegeService : IPrivilegeService
{
    private const int ErrorNotAllAssigned = 1300;

    public bool IsAdministrator()
    {
        using var identity = WindowsIdentity.GetCurrent();
        var principal = new WindowsPrincipal(identity);

        return principal.IsInRole(WindowsBuiltInRole.Administrator);
    }

    public PrivilegeOperationResult StartElevatedProcess(
        string? executablePath = null,
        string? arguments = null)
    {
#if NETFRAMEWORK
        var path = executablePath ?? System.Diagnostics.Process.GetCurrentProcess().MainModule?.FileName;
#else
        var path = executablePath ?? Environment.ProcessPath;
#endif

        if (string.IsNullOrWhiteSpace(path))
        {
            return PrivilegeOperationResult.Failure(
                null,
                "The executable path could not be resolved.");
        }

        try
        {
            Process.Start(
                new ProcessStartInfo
                {
                    FileName = path,
                    Arguments = arguments ?? string.Empty,
                    UseShellExecute = true,
                    Verb = "runas"
                });

            return PrivilegeOperationResult.Success();
        }
        catch (Win32Exception exception)
        {
            return PrivilegeOperationResult.Failure(
                exception.NativeErrorCode,
                exception.Message);
        }
        catch (InvalidOperationException exception)
        {
            return PrivilegeOperationResult.Failure(
                exception.HResult,
                exception.Message);
        }
    }

    public PrivilegeOperationResult EnablePrivilege(string privilegeName)
    {
        if (string.IsNullOrWhiteSpace(privilegeName)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(privilegeName));

        if (!SecurityNative.OpenProcessToken(
                ProcessNative.GetCurrentProcess(),
                NativeTokenAccessRights.AdjustPrivileges | NativeTokenAccessRights.Query,
                out var tokenHandle))
        {
            return CreateLastErrorResult(
                "Unable to open the current process token.");
        }

        try
        {
            if (!SecurityNative.LookupPrivilegeValue(
                    systemName: null,
                    privilegeName,
                    out var luid))
            {
                return CreateLastErrorResult(
                    $"Unable to resolve privilege '{privilegeName}'.");
            }

            var privileges = new NativeTokenPrivileges
            {
                PrivilegeCount = 1,
                Privileges = new NativeLuidAndAttributes
                {
                    Luid = luid,
                    Attributes = NativePrivilegeAttributes.Enabled
                }
            };

            if (!SecurityNative.AdjustTokenPrivileges(
                    tokenHandle,
                    disableAllPrivileges: false,
                    ref privileges,
                    bufferLength: 0,
                    previousState: IntPtr.Zero,
                    returnLength: IntPtr.Zero))
            {
                return CreateLastErrorResult(
                    $"Unable to enable privilege '{privilegeName}'.");
            }

            var lastError = Marshal.GetLastWin32Error();

            if (lastError == ErrorNotAllAssigned)
            {
                return PrivilegeOperationResult.Failure(
                    lastError,
                    $"The current token does not hold privilege '{privilegeName}'.");
            }

            return PrivilegeOperationResult.Success();
        }
        finally
        {
            ProcessNative.CloseHandle(tokenHandle);
        }
    }

    private static PrivilegeOperationResult CreateLastErrorResult(
        string fallbackMessage)
    {
        var errorCode = Marshal.GetLastWin32Error();
        var errorMessage = errorCode == 0
            ? fallbackMessage
            : new Win32Exception(errorCode).Message;

        return PrivilegeOperationResult.Failure(
            errorCode,
            errorMessage);
    }
}
