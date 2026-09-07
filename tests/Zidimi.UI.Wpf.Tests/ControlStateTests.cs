using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Zidimi.UI.Wpf.Controls.Breadcrumb;
using Zidimi.UI.Wpf.Controls.Carousel;
using Zidimi.UI.Wpf.Controls.ModalDialog;
using Zidimi.UI.Wpf.Controls.NumberBox;
using Zidimi.UI.Wpf.Controls.Pagination;
using Zidimi.UI.Wpf.Controls.ScrollBar;

namespace Zidimi.UI.Wpf.Tests;

public sealed class ControlStateTests
{
    [Fact]
    public async Task ModalDialog_RepeatedShowUsesOneSession_AndExternalCloseCompletesIt()
    {
        await StaTestHost.RunAsync(() =>
        {
            var dialog = new ZidimiModalDialog();
            Task<bool> first = dialog.ShowAsync();
            Task<bool> second = dialog.ShowAsync();

            Assert.Same(first, second);
            Assert.True(dialog.IsOpen);

            dialog.IsOpen = false;

            Assert.True(first.IsCompletedSuccessfully);
            Assert.False(first.Result);
        });
    }

    [Fact]
    public async Task Pagination_CoercesPageStateIntoValidRange()
    {
        await StaTestHost.RunAsync(() =>
        {
            var pagination = new ZidimiPagination { TotalPages = 0, PageIndex = 99, TotalCount = -1 };

            Assert.Equal(1, pagination.TotalPages);
            Assert.Equal(1, pagination.PageIndex);
            Assert.Equal(0, pagination.TotalCount);
        });
    }

    [Fact]
    public async Task NumberBox_MaintainsFiniteOrderedBounds()
    {
        await StaTestHost.RunAsync(() =>
        {
            var numberBox = new ZidimiNumberBox { Minimum = 0, Maximum = 10, Value = 8, Step = 2 };
            numberBox.Maximum = 5;

            Assert.Equal(5, numberBox.Maximum);
            Assert.Equal(5, numberBox.Value);
            Assert.Throws<ArgumentException>(() => numberBox.Step = 0);
            Assert.Throws<ArgumentException>(() => numberBox.Value = double.NaN);
        });
    }

    [Fact]
    public async Task Carousel_CoercesSelectionWhenItemsChange_AndRejectsInvalidTiming()
    {
        await StaTestHost.RunAsync(() =>
        {
            var carousel = new ZidimiCarousel();
            carousel.Items.Add("A");
            carousel.Items.Add("B");
            carousel.SelectedIndex = 10;
            Assert.Equal(1, carousel.SelectedIndex);

            carousel.Items.RemoveAt(1);
            Assert.Equal(0, carousel.SelectedIndex);
            Assert.Throws<ArgumentException>(() => carousel.Interval = TimeSpan.Zero);
            Assert.Throws<ArgumentException>(() => carousel.TransitionDuration = TimeSpan.FromMilliseconds(-1));
        });
    }

    [Fact]
    public async Task Breadcrumb_PreservesDuplicateSegmentsAndRootedPaths()
    {
        await StaTestHost.RunAsync(() =>
        {
            var breadcrumb = new ZidimiBreadcrumb { Path = @"C:\Foo\Bar\Foo" };

            Assert.Equal(4, breadcrumb.Segments.Count);
            Assert.Equal(@"C:\", breadcrumb.Segments[0].FullPath);
            Assert.Equal(@"C:\Foo\Bar\Foo", breadcrumb.Segments[3].FullPath);
            Assert.Equal(3, breadcrumb.Segments[3].Index);
        });
    }

    [Fact]
    public async Task ScrollBar_Thumb_PillShape_And_Radius_Are_Preserved()
    {
        await StaTestHost.RunAsync(() =>
        {
            var hSb = new ZidimiScrollBar { Orientation = Orientation.Horizontal, Minimum = 0, Maximum = 100, Value = 43.1, Width = 250, Height = 12 };
            hSb.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml") });
            hSb.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml") });
            hSb.ApplyTemplate();
            hSb.Measure(new Size(250, 12));
            hSb.Arrange(new Rect(0, 0, 250, 12));

            var hThumb = hSb.Track?.Thumb;
            Assert.NotNull(hThumb);
            Assert.True(hThumb.ActualWidth >= 28, $"Horizontal thumb width should be >= 28, but was {hThumb.ActualWidth}");

            var hBorder = VisualTreeHelper.GetChild(hThumb, 0) as Border;
            Assert.NotNull(hBorder);
            Assert.Equal(new CornerRadius(3), hBorder.CornerRadius);

            var vSb = new ZidimiScrollBar { Orientation = Orientation.Vertical, Minimum = 0, Maximum = 100, Value = 43.1, Width = 12, Height = 150 };
            vSb.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml") });
            vSb.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml") });
            vSb.ApplyTemplate();
            vSb.Measure(new Size(12, 150));
            vSb.Arrange(new Rect(0, 0, 12, 150));

            var vThumb = vSb.Track?.Thumb;
            Assert.NotNull(vThumb);
            Assert.True(vThumb.ActualHeight >= 28, $"Vertical thumb height should be >= 28, but was {vThumb.ActualHeight}");

            var vBorder = VisualTreeHelper.GetChild(vThumb, 0) as Border;
            Assert.NotNull(vBorder);
            Assert.Equal(new CornerRadius(3), vBorder.CornerRadius);
        });
    }

    [Fact]
    public async Task ScrollBar_Custom_CornerRadius_Is_Applied_To_Thumb()
    {
        await StaTestHost.RunAsync(() =>
        {
            var customSb = new ZidimiScrollBar
            {
                Orientation = Orientation.Horizontal,
                Minimum = 0,
                Maximum = 100,
                Value = 50,
                Width = 200,
                Height = 16,
                CornerRadius = new CornerRadius(6)
            };
            customSb.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Dark.xaml") });
            customSb.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml") });
            customSb.ApplyTemplate();
            customSb.Measure(new Size(200, 16));
            customSb.Arrange(new Rect(0, 0, 200, 16));

            var thumb = customSb.Track?.Thumb;
            Assert.NotNull(thumb);

            var border = VisualTreeHelper.GetChild(thumb, 0) as Border;
            Assert.NotNull(border);
            Assert.Equal(new CornerRadius(6), border.CornerRadius);
        });
    }

    [Fact]
    public async Task DataGrid_AppliesTemplateAndMeasuresProperly()
    {
        await StaTestHost.RunAsync(() =>
        {
            var dataGrid = new Zidimi.UI.Wpf.Controls.DataGrid.ZidimiDataGrid
            {
                Width = 400,
                Height = 100,
                AutoGenerateColumns = false
            };
            dataGrid.Columns.Add(new DataGridTextColumn { Header = "Col 1", Binding = new System.Windows.Data.Binding("Name") });
            for (int i = 0; i < 20; i++)
            {
                dataGrid.Items.Add(new { Name = $"Row {i}" });
            }

            dataGrid.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Zidimi.UI.Wpf;component/Themes/Generic.xaml") });
            dataGrid.ApplyTemplate();
            dataGrid.Measure(new Size(400, 100));
            dataGrid.Arrange(new Rect(0, 0, 400, 100));

            var sv = dataGrid.Template?.FindName("DG_ScrollViewer", dataGrid) as ScrollViewer;
            Assert.NotNull(sv);
            sv.ApplyTemplate();
            sv.Measure(new Size(400, 100));
            sv.Arrange(new Rect(0, 0, 400, 100));

            var vBar = sv.Template?.FindName("PART_VerticalScrollBar", sv);
            Assert.NotNull(vBar);
            System.Diagnostics.Debug.WriteLine($"VerticalScrollBar Type: {vBar.GetType().FullName}");
            Assert.IsType<Zidimi.UI.Wpf.Controls.ScrollBar.ZidimiScrollBar>(vBar);

            var zidimiBar = (Zidimi.UI.Wpf.Controls.ScrollBar.ZidimiScrollBar)vBar;
            zidimiBar.ApplyTemplate();
            zidimiBar.Measure(new Size(10, 100));
            zidimiBar.Arrange(new Rect(0, 0, 10, 100));

            var rootGrid = VisualTreeHelper.GetChild(zidimiBar, 0) as Grid;
            Assert.NotNull(rootGrid);
            Assert.Equal("Root", rootGrid.Name);

            var track = zidimiBar.Track;
            Assert.NotNull(track);
            Assert.NotNull(track.Thumb);

            track.Thumb.ApplyTemplate();
            var thumbBorder = VisualTreeHelper.GetChild(track.Thumb, 0) as Border;
            Assert.NotNull(thumbBorder);
            Assert.Equal("ThumbBackground", thumbBorder.Name);
        });
    }

    [Fact]
    public async Task Skeleton_DefaultValues_AndPropertyChanges()
    {
        await StaTestHost.RunAsync(() =>
        {
            var skeleton = new Zidimi.UI.Wpf.Controls.Skeleton.ZidimiSkeleton();

            Assert.True(skeleton.IsLoading);
            Assert.Equal(Zidimi.UI.Wpf.Controls.Skeleton.SkeletonShape.Rectangle, skeleton.Shape);
            Assert.Equal(Zidimi.UI.Wpf.Controls.Skeleton.SkeletonShimmerType.Horizontal, skeleton.ShimmerType);
            Assert.Equal(new CornerRadius(6), skeleton.CornerRadius);

            skeleton.ShimmerType = Zidimi.UI.Wpf.Controls.Skeleton.SkeletonShimmerType.Diagonal;
            Assert.Equal(Zidimi.UI.Wpf.Controls.Skeleton.SkeletonShimmerType.Diagonal, skeleton.ShimmerType);

            skeleton.Shape = Zidimi.UI.Wpf.Controls.Skeleton.SkeletonShape.Circle;
            Assert.Equal(Zidimi.UI.Wpf.Controls.Skeleton.SkeletonShape.Circle, skeleton.Shape);

            skeleton.IsLoading = false;
            Assert.False(skeleton.IsLoading);
        });
    }

    [Fact]
    public async Task MenuControls_ContextMenu_And_MenuSeparator_Properties()
    {
        await StaTestHost.RunAsync(() =>
        {
            var menu = new Zidimi.UI.Wpf.Controls.Menu.ZidimiContextMenu();
            Assert.Equal(new CornerRadius(8), menu.CornerRadius);

            var separator = new Zidimi.UI.Wpf.Controls.Menu.ZidimiMenuSeparator();
            Assert.Null(separator.Text);
            Assert.False(separator.HasText);

            separator.Text = "ACTIONS";
            Assert.Equal("ACTIONS", separator.Text);
            Assert.True(separator.HasText);

            separator.Text = "  ";
            Assert.False(separator.HasText);
        });
    }

    [Fact]
    public async Task SplitButton_DefaultValues_And_ButtonNamespace()
    {
        await StaTestHost.RunAsync(() =>
        {
            var splitButton = new Zidimi.UI.Wpf.Controls.Button.ZidimiSplitButton();
            Assert.Null(splitButton.Menu);
            Assert.Equal(new CornerRadius(6), splitButton.CornerRadius);

            var contextMenu = new Zidimi.UI.Wpf.Controls.Menu.ZidimiContextMenu();
            splitButton.Menu = contextMenu;
            Assert.Same(contextMenu, splitButton.Menu);
        });
    }
}
