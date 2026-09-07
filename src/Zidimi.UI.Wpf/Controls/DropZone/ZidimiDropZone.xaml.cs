using System.Windows;
using System.Windows.Controls;

namespace Zidimi.UI.Wpf.Controls.DropZone;

public class FilesDroppedEventArgs : RoutedEventArgs
{
    public IReadOnlyList<string> Files { get; }

    public FilesDroppedEventArgs(RoutedEvent routedEvent, IReadOnlyList<string> files) : base(routedEvent)
    {
        Files = files;
    }
}

/// <summary>
/// Modern drag-and-drop file landing zone with dashed border, upload icon, and hover animations.
/// </summary>
public class ZidimiDropZone : Control
{
    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(ZidimiDropZone),
            new PropertyMetadata("Drag & Drop Files Here"));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(ZidimiDropZone),
            new PropertyMetadata("or click to browse local folders/files"));

    public static readonly DependencyProperty IsDraggingOverProperty =
        DependencyProperty.Register(nameof(IsDraggingOver), typeof(bool), typeof(ZidimiDropZone),
            new PropertyMetadata(false));

    public static readonly RoutedEvent FilesDroppedEvent =
        EventManager.RegisterRoutedEvent(nameof(FilesDropped), RoutingStrategy.Bubble,
            typeof(EventHandler<FilesDroppedEventArgs>), typeof(ZidimiDropZone));

    public event EventHandler<FilesDroppedEventArgs> FilesDropped
    {
        add => AddHandler(FilesDroppedEvent, value);
        remove => RemoveHandler(FilesDroppedEvent, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool IsDraggingOver
    {
        get => (bool)GetValue(IsDraggingOverProperty);
        set => SetValue(IsDraggingOverProperty, value);
    }

    static ZidimiDropZone()
    {
        DefaultStyleKeyProperty.OverrideMetadata(typeof(ZidimiDropZone), new FrameworkPropertyMetadata(typeof(ZidimiDropZone)));
    }

    public ZidimiDropZone()
    {
        AllowDrop = true;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            e.Effects = DragDropEffects.Copy;
            IsDraggingOver = true;
            e.Handled = true;
        }
    }

    protected override void OnDragLeave(DragEventArgs e)
    {
        base.OnDragLeave(e);
        IsDraggingOver = false;
    }

    protected override void OnDrop(DragEventArgs e)
    {
        base.OnDrop(e);
        IsDraggingOver = false;

        if (e.Data.GetDataPresent(DataFormats.FileDrop))
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] files && files.Length > 0)
            {
                RaiseEvent(new FilesDroppedEventArgs(FilesDroppedEvent, files));
                e.Handled = true;
            }
        }
    }
}
