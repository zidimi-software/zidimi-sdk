using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Zidimi.Windows.Interop.Graphics;

namespace Zidimi.Windows.Graphics;

/// <summary>Compiles HLSL pixel shaders using the Windows Direct3D compiler.</summary>
public static class HlslCompiler
{
    private const uint EnableStrictness = 1;

    public static byte[] CompilePixelShader(string source, string entryPoint = "main", string profile = "ps_3_0")
    {
        if (string.IsNullOrWhiteSpace(source)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(source));
        if (string.IsNullOrWhiteSpace(entryPoint)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(entryPoint));
        if (string.IsNullOrWhiteSpace(profile)) throw new ArgumentException("Value cannot be null or whitespace.", nameof(profile));

        var sourceBytes = Encoding.UTF8.GetBytes(source + "\0");
        var sourcePointer = Marshal.AllocHGlobal(sourceBytes.Length);
        IntPtr code = IntPtr.Zero;
        IntPtr errors = IntPtr.Zero;
        try
        {
            Marshal.Copy(sourceBytes, 0, sourcePointer, sourceBytes.Length);
            int hr = D3DCompilerNative.D3DCompile(
                sourcePointer,
                (nuint)(sourceBytes.Length - 1),
                "ZidimiImageEffects.hlsl",
                IntPtr.Zero,
                IntPtr.Zero,
                entryPoint,
                profile,
                EnableStrictness,
                0,
                out code,
                out errors);

            if (hr < 0)
            {
                string message = errors == IntPtr.Zero
                    ? $"D3DCompile failed with HRESULT 0x{hr:X8}."
                    : Encoding.UTF8.GetString(D3DCompilerNative.ReadBlob(errors)).TrimEnd('\0');
                throw new Win32Exception(hr, message);
            }

            return D3DCompilerNative.ReadBlob(code);
        }
        finally
        {
            if (code != IntPtr.Zero) D3DCompilerNative.ReleaseBlob(code);
            if (errors != IntPtr.Zero) D3DCompilerNative.ReleaseBlob(errors);
            Marshal.FreeHGlobal(sourcePointer);
        }
    }
}
