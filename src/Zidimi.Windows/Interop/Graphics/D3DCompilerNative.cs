using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Graphics;

internal static class D3DCompilerNative
{
    [DllImport("d3dcompiler_47.dll", CallingConvention = CallingConvention.Winapi, CharSet = CharSet.Ansi)]
    internal static extern int D3DCompile(
        IntPtr sourceData,
        nuint sourceDataSize,
        string? sourceName,
        IntPtr defines,
        IntPtr include,
        string entryPoint,
        string target,
        uint flags1,
        uint flags2,
        out IntPtr code,
        out IntPtr errors);

    internal static void ReleaseBlob(IntPtr blob)
    {
        if (blob == IntPtr.Zero) return;
        var vtable = Marshal.ReadIntPtr(blob);
        var release = Marshal.GetDelegateForFunctionPointer<ReleaseDelegate>(Marshal.ReadIntPtr(vtable, 2 * IntPtr.Size));
        release(blob);
    }

    internal static byte[] ReadBlob(IntPtr blob)
    {
        if (blob == IntPtr.Zero) return [];
        var vtable = Marshal.ReadIntPtr(blob);
        var getPointer = Marshal.GetDelegateForFunctionPointer<GetBufferPointerDelegate>(Marshal.ReadIntPtr(vtable, 3 * IntPtr.Size));
        var getSize = Marshal.GetDelegateForFunctionPointer<GetBufferSizeDelegate>(Marshal.ReadIntPtr(vtable, 4 * IntPtr.Size));
        var pointer = getPointer(blob);
        var size = checked((int)getSize(blob));
        var data = new byte[size];
        if (size > 0) Marshal.Copy(pointer, data, 0, size);
        return data;
    }

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate uint ReleaseDelegate(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate IntPtr GetBufferPointerDelegate(IntPtr self);

    [UnmanagedFunctionPointer(CallingConvention.StdCall)]
    private delegate nuint GetBufferSizeDelegate(IntPtr self);
}
