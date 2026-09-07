using Zidimi.Windows.NotificationArea;

namespace Zidimi.Windows.Tests;

public sealed class NotificationAreaServiceTests
{
    [Fact]
    public void GetCallback_DecodesKnownShellMessages()
    {
        var service = new NotificationAreaService();

        Assert.Equal(NotificationAreaCallback.LeftClick, service.GetCallback(new IntPtr(0x0202)));
        Assert.Equal(NotificationAreaCallback.LeftDoubleClick, service.GetCallback(new IntPtr(0x0203)));
        Assert.Equal(NotificationAreaCallback.RightClick, service.GetCallback(new IntPtr(0x0205)));
        Assert.Equal(NotificationAreaCallback.MiddleClick, service.GetCallback(new IntPtr(0x0208)));
        Assert.Equal(NotificationAreaCallback.BalloonClick, service.GetCallback(new IntPtr(0x0405)));
        Assert.Equal(NotificationAreaCallback.None, service.GetCallback(new IntPtr(0x1234)));
    }

    [Fact]
    public void CreateIcon_InvalidIco_ReturnsNull()
    {
        var service = new NotificationAreaService();
        Assert.Null(service.CreateIcon([0, 1, 2, 3, 4, 5]));
    }
}
