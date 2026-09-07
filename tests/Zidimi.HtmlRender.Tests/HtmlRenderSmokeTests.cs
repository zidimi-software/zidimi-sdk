using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using WinFormsRender = Zidimi.HtmlRender.WinForms.HtmlRender;
using WpfRender = Zidimi.HtmlRender.Wpf.HtmlRender;

namespace Zidimi.HtmlRender.Tests;

public class HtmlRenderSmokeTests
{
    [Fact]
    public async Task WinForms_RenderToImageAsync_ProducesValidBitmap()
    {
        var html = "<html><body><h1 style='color:red;'>Hello Zidimi HTML Render</h1><p>Testing WinForms render.</p></body></html>";
        using var image = await WinFormsRender.RenderToImageAsync(html, new System.Drawing.Size(400, 200));

        Assert.NotNull(image);
        Assert.True(image.Width > 0);
        Assert.True(image.Height > 0);
    }

    [Fact]
    public void Wpf_RenderToImageAsync_ProducesValidBitmap()
    {
        Exception? threadEx = null;
        var thread = new Thread(() =>
        {
            try
            {
                var html = "<html><body><h1 style='color:blue;'>Hello Zidimi WPF Render</h1><p>Testing WPF render.</p></body></html>";
                var task = WpfRender.RenderToImageAsync(html, new System.Windows.Size(400, 200));
                var bitmap = task.GetAwaiter().GetResult();

                Assert.NotNull(bitmap);
                Assert.True(bitmap.Width > 0);
                Assert.True(bitmap.Height > 0);
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (threadEx != null)
        {
            throw threadEx;
        }
    }

    [Fact]
    public async Task WinForms_HtmlContainer_CanSetHtml()
    {
        using var container = new Zidimi.HtmlRender.WinForms.HtmlContainer();
        await container.SetHtml("<div style='font-size: 14px;'>Content test</div>");
        Assert.NotNull(container);
    }

    [Fact]
    public void Wpf_HtmlContainer_CanSetHtml()
    {
        Exception? threadEx = null;
        var thread = new Thread(() =>
        {
            try
            {
                var container = new Zidimi.HtmlRender.Wpf.HtmlContainer();
                container.SetHtml("<div style='font-size: 14px;'>Content test</div>").GetAwaiter().GetResult();
                Assert.NotNull(container);
            }
            catch (Exception ex)
            {
                threadEx = ex;
            }
        });

        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (threadEx != null)
        {
            throw threadEx;
        }
    }
}
