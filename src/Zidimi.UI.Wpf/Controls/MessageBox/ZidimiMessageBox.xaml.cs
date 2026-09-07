using Zidimi.UI.Wpf.Controls.Window;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace Zidimi.UI.Wpf.Controls.MessageBox;

/// <summary>
/// Theme-aware message box built on <see cref="ZidimiWindow"/> while reusing
/// WPF's native <see cref="MessageBoxButton"/>, <see cref="MessageBoxImage"/>
/// and <see cref="MessageBoxResult"/> contracts.
/// </summary>
public partial class ZidimiMessageBox : ZidimiWindow
{
    private readonly MessageBoxButton _buttons;
    private readonly MessageBoxResult _closeResult;
    private MessageBoxResult _result = MessageBoxResult.None;

    public ZidimiMessageBox()
    {
        InitializeComponent();
    }

    private ZidimiMessageBox(
        string messageBoxText,
        string caption,
        MessageBoxButton buttons,
        MessageBoxImage icon,
        MessageBoxResult defaultResult) : this()
    {
        ValidateButtons(buttons);
        ValidateDefaultResult(buttons, defaultResult);

        _buttons = buttons;
        _closeResult = ResolveCloseResult(buttons);

        Title = string.IsNullOrWhiteSpace(caption) ? "Zidimi" : caption;
        MessageBody.Text = messageBoxText ?? string.Empty;
        IsCloseButtonEnabled = buttons != MessageBoxButton.YesNo;

        ConfigureButtons(buttons, defaultResult);
        ConfigureIcon(icon);
    }

    public static MessageBoxResult Show(
        string messageBoxText,
        string caption = "",
        MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage icon = MessageBoxImage.None,
        MessageBoxResult defaultResult = MessageBoxResult.None)
        => Show(null, messageBoxText, caption, buttons, icon, defaultResult);

    public static MessageBoxResult Show(
        System.Windows.Window? owner,
        string messageBoxText,
        string caption = "",
        MessageBoxButton buttons = MessageBoxButton.OK,
        MessageBoxImage icon = MessageBoxImage.None,
        MessageBoxResult defaultResult = MessageBoxResult.None)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is not null && !dispatcher.CheckAccess())
        {
            return dispatcher.Invoke(() =>
                Show(owner, messageBoxText, caption, buttons, icon, defaultResult));
        }

        var dialog = new ZidimiMessageBox(
            messageBoxText,
            caption,
            buttons,
            icon,
            defaultResult);

        if (owner is { IsLoaded: true, IsVisible: true } && !ReferenceEquals(owner, dialog))
        {
            dialog.Owner = owner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            dialog.ShowInTaskbar = true;
        }

        dialog.ShowDialog();
        return dialog._result;
    }

    private void ConfigureButtons(MessageBoxButton buttons, MessageBoxResult defaultResult)
    {
        OkButton.Visibility = buttons is MessageBoxButton.OK or MessageBoxButton.OKCancel
            ? Visibility.Visible
            : Visibility.Collapsed;
        CancelButton.Visibility = buttons is MessageBoxButton.OKCancel or MessageBoxButton.YesNoCancel
            ? Visibility.Visible
            : Visibility.Collapsed;
        YesButton.Visibility = buttons is MessageBoxButton.YesNo or MessageBoxButton.YesNoCancel
            ? Visibility.Visible
            : Visibility.Collapsed;
        NoButton.Visibility = buttons is MessageBoxButton.YesNo or MessageBoxButton.YesNoCancel
            ? Visibility.Visible
            : Visibility.Collapsed;

        var resolvedDefault = defaultResult == MessageBoxResult.None
            ? GetDefaultResult(buttons)
            : defaultResult;

        OkButton.IsDefault = resolvedDefault == MessageBoxResult.OK;
        CancelButton.IsDefault = resolvedDefault == MessageBoxResult.Cancel;
        YesButton.IsDefault = resolvedDefault == MessageBoxResult.Yes;
        NoButton.IsDefault = resolvedDefault == MessageBoxResult.No;
    }

    private void ConfigureIcon(MessageBoxImage icon)
    {
        if (icon == MessageBoxImage.None)
        {
            MessageIconContainer.Visibility = Visibility.Collapsed;
            return;
        }

        var (geometryKey, brushKey) = (int)icon switch
        {
            16 => ("Icon.Status.Warning", "DangerBrush"),
            32 => ("Icon.Status.Info", "AccentBrush"),
            48 => ("Icon.Status.Warning", "WarningBrush"),
            64 => ("Icon.Status.Info", "AccentBrush"),
            _ => ("Icon.Status.Info", "AccentBrush")
        };

        MessageIcon.Data = TryFindResource(geometryKey) as Geometry;
        MessageIcon.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, brushKey);
    }

    private void SetResultAndClose(MessageBoxResult result)
    {
        _result = result;
        Close();
    }

    private void OnOkClick(object sender, RoutedEventArgs e)
        => SetResultAndClose(MessageBoxResult.OK);

    private void OnCancelClick(object sender, RoutedEventArgs e)
        => SetResultAndClose(MessageBoxResult.Cancel);

    private void OnYesClick(object sender, RoutedEventArgs e)
        => SetResultAndClose(MessageBoxResult.Yes);

    private void OnNoClick(object sender, RoutedEventArgs e)
        => SetResultAndClose(MessageBoxResult.No);

    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;

        if (_buttons == MessageBoxButton.YesNo)
        {
            e.Handled = true;
            return;
        }

        SetResultAndClose(_closeResult);
        e.Handled = true;
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_result != MessageBoxResult.None)
            return;

        if (_buttons == MessageBoxButton.YesNo)
        {
            e.Cancel = true;
            return;
        }

        _result = _closeResult;
    }

    private static MessageBoxResult GetDefaultResult(MessageBoxButton buttons) => buttons switch
    {
        MessageBoxButton.OK => MessageBoxResult.OK,
        MessageBoxButton.OKCancel => MessageBoxResult.OK,
        MessageBoxButton.YesNo => MessageBoxResult.Yes,
        MessageBoxButton.YesNoCancel => MessageBoxResult.Yes,
        _ => throw new InvalidEnumArgumentException(nameof(buttons), (int)buttons, typeof(MessageBoxButton))
    };

    private static MessageBoxResult ResolveCloseResult(MessageBoxButton buttons) => buttons switch
    {
        MessageBoxButton.OK => MessageBoxResult.OK,
        MessageBoxButton.OKCancel => MessageBoxResult.Cancel,
        MessageBoxButton.YesNo => MessageBoxResult.None,
        MessageBoxButton.YesNoCancel => MessageBoxResult.Cancel,
        _ => throw new InvalidEnumArgumentException(nameof(buttons), (int)buttons, typeof(MessageBoxButton))
    };

    private static void ValidateButtons(MessageBoxButton buttons)
    {
        if (buttons is MessageBoxButton.OK
            or MessageBoxButton.OKCancel
            or MessageBoxButton.YesNo
            or MessageBoxButton.YesNoCancel)
        {
            return;
        }

        throw new InvalidEnumArgumentException(nameof(buttons), (int)buttons, typeof(MessageBoxButton));
    }

    private static void ValidateDefaultResult(MessageBoxButton buttons, MessageBoxResult defaultResult)
    {
        if (defaultResult == MessageBoxResult.None)
            return;

        var isAvailable = buttons switch
        {
            MessageBoxButton.OK => defaultResult == MessageBoxResult.OK,
            MessageBoxButton.OKCancel => defaultResult is MessageBoxResult.OK or MessageBoxResult.Cancel,
            MessageBoxButton.YesNo => defaultResult is MessageBoxResult.Yes or MessageBoxResult.No,
            MessageBoxButton.YesNoCancel => defaultResult is MessageBoxResult.Yes or MessageBoxResult.No or MessageBoxResult.Cancel,
            _ => false
        };

        if (!isAvailable)
        {
            throw new ArgumentException(
                $"Default result '{defaultResult}' is not available for '{buttons}'.",
                nameof(defaultResult));
        }
    }
}
