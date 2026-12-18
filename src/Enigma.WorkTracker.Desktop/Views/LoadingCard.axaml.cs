using Avalonia.Controls;

namespace Enigma.WorkTracker.Desktop.Views;

/// <summary>The overlay card shown while the storage opens at startup, or while a long operation runs.</summary>
public partial class LoadingCard : UserControl
{
    public LoadingCard()
    {
        InitializeComponent();
    }

    /// <summary>The text above the progress bar; "Loading your data…" by default.</summary>
    public string? Message
    {
        get => MessageText.Text;
        set => MessageText.Text = value;
    }
}
