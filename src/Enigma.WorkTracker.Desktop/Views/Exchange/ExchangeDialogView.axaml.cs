using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;

namespace Enigma.WorkTracker.Desktop.Views.Exchange;

/// <summary>The checkbox tree of the export and import dialogs.</summary>
public partial class ExchangeDialogView : UserControl
{
    public ExchangeDialogView()
    {
        InitializeComponent();

        // Tunnelling, so Space toggles the selected row's box before the tree uses the key itself.
        NodeTree.AddHandler(KeyDownEvent, OnTreeKeyDown, RoutingStrategies.Tunnel);
    }

    private void OnTreeKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Space && NodeTree.SelectedItem is ExchangeNodeViewModel node)
        {
            node.IsChecked = node.IsChecked != true;
            e.Handled = true;
        }
    }
}
