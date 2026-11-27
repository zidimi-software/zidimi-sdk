using System.ComponentModel;
using System.Runtime.InteropServices;
using Zidimi.Windows.Interop.Memory;
using Zidimi.Windows.Interop.Processes;

namespace Zidimi.Windows.Memory;

/// <summary>High-level Windows physical-memory and process working-set operations.</summary>
public sealed class MemoryService : IMemoryService
{
    public MemoryStatus GetStatus()
    {
        var nativeStatus = NativeMemoryStatus.Create();
        if (!MemoryNative.GlobalMemoryStatusEx(ref nativeStatus))
        {
            var error = Marshal.GetLastWin32Error();
            throw new Win32Exception(error, "GlobalMemoryStatusEx failed to read physical memory status.");
        }

        var usedBytes = nativeStatus.TotalPhysical - nativeStatus.AvailablePhysical;
        var usagePercentage = nativeStatus.TotalPhysical == 0
            ? 0
            : (double)usedBytes / nativeStatus.TotalPhysical * 100d;

        return new MemoryStatus(
            nativeStatus.TotalPhysical,
            nativeStatus.AvailablePhysical,
            usedBytes,
            Math.Round(usagePercentage, 1));
    }

    public MemoryTrimResult TrimCurrentProcessWorkingSet()
        => TrimWorkingSet(ProcessNative.GetCurrentProcess(), ownsHandle: false);

    public MemoryTrimResult TrimProcessWorkingSet(int processId)
    {
        if (processId <= 0) throw new ArgumentOutOfRangeException(nameof(processId));

        var processHandle = ProcessNative.OpenProcess(
            NativeProcessAccessRights.SetQuota | NativeProcessAccessRights.QueryInformation,
            inheritHandle: false,
            processId);

        if (processHandle == IntPtr.Zero)
            return CreateLastErrorResult("Unable to open the target process.");

        return TrimWorkingSet(processHandle, ownsHandle: true);
    }

    private static MemoryTrimResult TrimWorkingSet(IntPtr processHandle, bool ownsHandle)
    {
        try
        {
            if (MemoryNative.EmptyWorkingSet(processHandle) != 0)
                return MemoryTrimResult.Success();

            return CreateLastErrorResult("Windows failed to trim the process working set.");
        }
        finally
        {
            if (ownsHandle) ProcessNative.CloseHandle(processHandle);
        }
    }

    private static MemoryTrimResult CreateLastErrorResult(string fallbackMessage)
    {
        var errorCode = Marshal.GetLastWin32Error();
        var message = errorCode == 0 ? fallbackMessage : new Win32Exception(errorCode).Message;
        return MemoryTrimResult.Failure(errorCode, message);
    }
}
