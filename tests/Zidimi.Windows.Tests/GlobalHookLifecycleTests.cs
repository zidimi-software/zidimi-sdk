using Zidimi.Windows.Input;

namespace Zidimi.Windows.Tests;

public sealed class GlobalHookLifecycleTests
{
    [Fact]
    public void KeyboardHook_CanManageHotKeysWithoutInstallingNativeHook()
    {
        var hook = new GlobalKeyboardHook(startImmediately: false);
        int calls = 0;

        hook.RegisterHotKey(GlobalKeyModifiers.Control, 0x41, () => calls++);
        Assert.True(hook.UnregisterHotKey(GlobalKeyModifiers.Control, 0x41));
        Assert.False(hook.UnregisterHotKey(GlobalKeyModifiers.Control, 0x41));
        Assert.False(hook.IsRunning);

        hook.Dispose();
        Assert.Throws<ObjectDisposedException>(() =>
            hook.RegisterHotKey(GlobalKeyModifiers.Control, 0x41, () => calls++));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void MouseHook_CanBeDisposedWithoutInstallingNativeHook()
    {
        var hook = new GlobalMouseHook(startImmediately: false);
        Assert.False(hook.IsRunning);
        hook.Dispose();
        Assert.Throws<ObjectDisposedException>(hook.Start);
    }
}
