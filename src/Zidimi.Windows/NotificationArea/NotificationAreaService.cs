using System.Buffers.Binary;
using System.ComponentModel;
using Zidimi.Windows.Interop.NotificationArea;

namespace Zidimi.Windows.NotificationArea;

/// <summary>Default Windows Shell notification-area implementation.</summary>
public sealed class NotificationAreaService : INotificationAreaService
{
    private static readonly Lazy<uint> TaskbarCreatedMessage = new(RegisterTaskbarCreatedMessageCore);

    public NotificationAreaIconHandle? CreateIcon(ReadOnlySpan<byte> icoData, int desiredWidth = 32, int desiredHeight = 32)
    {
        if (icoData.Length < 6 || desiredWidth <= 0 || desiredHeight <= 0)
            return null;

        if (!TryGetBestIconEntry(icoData, desiredWidth, desiredHeight, out var imageOffset, out var imageSize))
            return null;

        var imageBits = icoData.Slice(imageOffset, imageSize).ToArray();
        var handle = NotificationAreaNative.CreateIconFromResourceEx(
            imageBits,
            (uint)imageBits.Length,
            fIcon: true,
            dwVersion: 0x00030000,
            desiredWidth,
            desiredHeight,
            0);

        return handle == IntPtr.Zero ? null : new NotificationAreaIconHandle(handle);
    }

    public bool AddIcon(
        IntPtr windowHandle,
        uint iconId,
        uint callbackMessage,
        NotificationAreaIconHandle? iconHandle,
        string? tooltip)
    {
        var data = NotificationAreaNativeData.Create();
        data.HWnd = windowHandle;
        data.UID = iconId;
        data.UFlags = NotificationAreaNative.NifMessage
                    | NotificationAreaNative.NifTip
                    | NotificationAreaNative.NifShowTip
                    | (iconHandle is null || iconHandle.IsInvalid ? 0u : NotificationAreaNative.NifIcon);
        data.UCallbackMessage = callbackMessage;
        data.HIcon = iconHandle?.DangerousGetHandle() ?? IntPtr.Zero;
        data.SzTip = tooltip ?? string.Empty;

        if (!NotificationAreaNative.Shell_NotifyIcon(NotificationAreaNative.NimAdd, ref data))
            return false;

        data.UTimeoutOrVersion = NotificationAreaNative.NotifyIconVersion4;
        NotificationAreaNative.Shell_NotifyIcon(NotificationAreaNative.NimSetVersion, ref data);
        return true;
    }

    public bool ModifyIcon(
        IntPtr windowHandle,
        uint iconId,
        NotificationAreaIconHandle? iconHandle = null,
        string? tooltip = null)
    {
        if (iconHandle is null && tooltip is null)
            return true;

        var data = NotificationAreaNativeData.Create();
        data.HWnd = windowHandle;
        data.UID = iconId;

        if (iconHandle is not null)
        {
            data.UFlags |= NotificationAreaNative.NifIcon;
            data.HIcon = iconHandle.IsInvalid ? IntPtr.Zero : iconHandle.DangerousGetHandle();
        }

        if (tooltip is not null)
        {
            data.UFlags |= NotificationAreaNative.NifTip | NotificationAreaNative.NifShowTip;
            data.SzTip = tooltip;
        }

        return NotificationAreaNative.Shell_NotifyIcon(NotificationAreaNative.NimModify, ref data);
    }

    public bool RemoveIcon(IntPtr windowHandle, uint iconId)
    {
        var data = NotificationAreaNativeData.Create();
        data.HWnd = windowHandle;
        data.UID = iconId;
        return NotificationAreaNative.Shell_NotifyIcon(NotificationAreaNative.NimDelete, ref data);
    }

    public bool ShowBalloon(
        IntPtr windowHandle,
        uint iconId,
        string? title,
        string? message,
        NotificationAreaBalloonIcon icon = NotificationAreaBalloonIcon.Info,
        int timeoutMilliseconds = 3000)
    {
        var data = NotificationAreaNativeData.Create();
        data.HWnd = windowHandle;
        data.UID = iconId;
        data.UFlags = NotificationAreaNative.NifInfo;
        data.SzInfoTitle = title ?? string.Empty;
        data.SzInfo = message ?? string.Empty;
        data.UTimeoutOrVersion = (uint)Math.Min(30000, Math.Max(1000, timeoutMilliseconds));
        data.DwInfoFlags = icon switch
        {
            NotificationAreaBalloonIcon.Info => NotificationAreaNative.NiifInfo,
            NotificationAreaBalloonIcon.Warning => NotificationAreaNative.NiifWarning,
            NotificationAreaBalloonIcon.Error => NotificationAreaNative.NiifError,
            _ => NotificationAreaNative.NiifNone
        };

        return NotificationAreaNative.Shell_NotifyIcon(NotificationAreaNative.NimModify, ref data);
    }

    public uint RegisterTaskbarCreatedMessage() => TaskbarCreatedMessage.Value;

    private static uint RegisterTaskbarCreatedMessageCore()
    {
        var message = NotificationAreaNative.RegisterWindowMessage("TaskbarCreated");
        if (message == 0)
            throw new Win32Exception();
        return message;
    }

    public NotificationAreaCallback GetCallback(IntPtr lParam)
        => (uint)(lParam.ToInt64() & 0xFFFF) switch
        {
            NotificationAreaNative.WmLButtonUp => NotificationAreaCallback.LeftClick,
            NotificationAreaNative.WmLButtonDblClk => NotificationAreaCallback.LeftDoubleClick,
            NotificationAreaNative.WmRButtonUp => NotificationAreaCallback.RightClick,
            NotificationAreaNative.WmMButtonUp => NotificationAreaCallback.MiddleClick,
            NotificationAreaNative.NinBalloonUserClick => NotificationAreaCallback.BalloonClick,
            _ => NotificationAreaCallback.None
        };

    public bool SetForegroundWindow(IntPtr windowHandle)
        => NotificationAreaNative.SetForegroundWindow(windowHandle);

    public bool SetFocus(IntPtr windowHandle, uint iconId)
    {
        var data = NotificationAreaNativeData.Create();
        data.HWnd = windowHandle;
        data.UID = iconId;
        return NotificationAreaNative.Shell_NotifyIcon(NotificationAreaNative.NimSetFocus, ref data);
    }

    private static bool TryGetBestIconEntry(
        ReadOnlySpan<byte> icoData,
        int desiredWidth,
        int desiredHeight,
        out int imageOffset,
        out int imageSize)
    {
        imageOffset = 0;
        imageSize = 0;

        ushort reserved = BinaryPrimitives.ReadUInt16LittleEndian(icoData[..2]);
        ushort type = BinaryPrimitives.ReadUInt16LittleEndian(icoData.Slice(2, 2));
        ushort count = BinaryPrimitives.ReadUInt16LittleEndian(icoData.Slice(4, 2));
        if (reserved != 0 || type != 1 || count == 0)
            return false;

        const int directoryEntrySize = 16;
        int directoryEnd;
        try
        {
            directoryEnd = checked(6 + count * directoryEntrySize);
        }
        catch (OverflowException)
        {
            return false;
        }

        if (directoryEnd > icoData.Length)
            return false;

        var bestScore = long.MaxValue;
        for (int i = 0; i < count; i++)
        {
            int entryOffset = 6 + i * directoryEntrySize;
            int width = icoData[entryOffset] == 0 ? 256 : icoData[entryOffset];
            int height = icoData[entryOffset + 1] == 0 ? 256 : icoData[entryOffset + 1];
            int bytesInResource = BinaryPrimitives.ReadInt32LittleEndian(icoData.Slice(entryOffset + 8, 4));
            int resourceOffset = BinaryPrimitives.ReadInt32LittleEndian(icoData.Slice(entryOffset + 12, 4));

            if (bytesInResource <= 0 || resourceOffset < 0 || resourceOffset > icoData.Length - bytesInResource)
                continue;

            long sizePenalty = Math.Abs(width - desiredWidth) + Math.Abs(height - desiredHeight);
            long preferencePenalty = width >= desiredWidth && height >= desiredHeight ? 0 : 1000;
            long score = preferencePenalty + sizePenalty;
            if (score >= bestScore)
                continue;

            bestScore = score;
            imageOffset = resourceOffset;
            imageSize = bytesInResource;
        }

        return imageSize > 0;
    }
}
