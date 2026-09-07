using System.Runtime.InteropServices;

namespace Zidimi.Windows.Interop.Common;

[StructLayout(LayoutKind.Sequential)]
internal struct NativePoint
{
    internal int X;
    internal int Y;
}
