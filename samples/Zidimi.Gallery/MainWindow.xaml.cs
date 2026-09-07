using Zidimi.Gallery.ViewModels;
using Zidimi.UI.Wpf.Controls.Window;

namespace Zidimi.Gallery;

public partial class MainWindow : ZidimiWindow
{
    public MainWindow(GalleryNavigationViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
