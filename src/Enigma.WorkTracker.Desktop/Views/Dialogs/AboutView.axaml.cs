using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Views.Dialogs;

/// <summary>
/// The content of the About dialog: the application's icon, its name, which build is running, and its copyright.
/// Logic-free: everything shown comes from <see cref="ViewModels.Dialogs.AboutViewModel"/>.
/// </summary>
public partial class AboutView : UserControl
{
    public AboutView()
    {
        InitializeComponent();
    }
}
