using Zidimi.Windows.Interop.Graphics;

namespace Zidimi.Windows.Graphics;

/// <summary>
/// Low-level managed facade for the small GDI surface retained by Zidimi.
/// Callers own handles returned by create methods and must release them with
/// <see cref="DeleteDeviceContext"/> or <see cref="DeleteObject"/> as appropriate.
/// </summary>
public static class GdiApi
{
    public static bool BitBlockTransfer(
        IntPtr destinationDeviceContext,
        int x,
        int y,
        int width,
        int height,
        IntPtr sourceDeviceContext,
        int sourceX,
        int sourceY,
        RasterOperation operation = RasterOperation.SourceCopy)
        => GdiNative.BitBlt(
            destinationDeviceContext,
            x,
            y,
            width,
            height,
            sourceDeviceContext,
            sourceX,
            sourceY,
            (uint)operation) != 0;

    public static bool StretchBlockTransfer(
        IntPtr destinationDeviceContext,
        int destinationX,
        int destinationY,
        int destinationWidth,
        int destinationHeight,
        IntPtr sourceDeviceContext,
        int sourceX,
        int sourceY,
        int sourceWidth,
        int sourceHeight,
        RasterOperation operation = RasterOperation.SourceCopy)
        => GdiNative.StretchBlt(
            destinationDeviceContext,
            destinationX,
            destinationY,
            destinationWidth,
            destinationHeight,
            sourceDeviceContext,
            sourceX,
            sourceY,
            sourceWidth,
            sourceHeight,
            (uint)operation);

    public static IntPtr CreateCompatibleDeviceContext(IntPtr deviceContext)
        => GdiNative.CreateCompatibleDC(deviceContext);

    public static IntPtr CreateCompatibleBitmap(
        IntPtr deviceContext,
        int width,
        int height)
        => GdiNative.CreateCompatibleBitmap(deviceContext, width, height);

    public static bool DeleteDeviceContext(IntPtr deviceContext)
        => GdiNative.DeleteDC(deviceContext);

    public static bool DeleteObject(IntPtr gdiObject)
        => GdiNative.DeleteObject(gdiObject);

    public static IntPtr SelectObject(
        IntPtr deviceContext,
        IntPtr gdiObject)
        => GdiNative.SelectObject(deviceContext, gdiObject);

    public static IntPtr CreateRoundedRectangleRegion(
        int left,
        int top,
        int right,
        int bottom,
        int ellipseWidth,
        int ellipseHeight)
        => GdiNative.CreateRoundRectRgn(
            left,
            top,
            right,
            bottom,
            ellipseWidth,
            ellipseHeight);

    public static IntPtr CreateRectangleRegion(
        int left,
        int top,
        int right,
        int bottom)
        => GdiNative.CreateRectRgn(left, top, right, bottom);

    public static int CombineRegions(
        IntPtr destinationRegion,
        IntPtr sourceRegion1,
        IntPtr sourceRegion2,
        RegionCombineMode mode)
        => GdiNative.CombineRgn(
            destinationRegion,
            sourceRegion1,
            sourceRegion2,
            (int)mode);

    public static uint SetBackgroundColor(
        IntPtr deviceContext,
        int colorReference)
        => GdiNative.SetBkColor(deviceContext, colorReference);

    public static IntPtr CreateSolidBrush(uint colorReference)
        => GdiNative.CreateSolidBrush(colorReference);

    public static bool DrawRectangle(
        IntPtr deviceContext,
        int left,
        int top,
        int right,
        int bottom)
        => GdiNative.Rectangle(
            deviceContext,
            left,
            top,
            right,
            bottom);
}
