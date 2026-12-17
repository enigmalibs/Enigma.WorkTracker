using System;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Input;
using Enigma.WorkTracker.Desktop.ViewModels;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;

namespace Enigma.WorkTracker.Desktop.Views;

/// <summary>View logic only: the assistant panel's width follows its grip, and focus leaves the panel when it closes.</summary>
public partial class MainWindow : Window
{
    private const double MinAssistantWidth = 320;
    private const double MaxAssistantWidth = 720;
    private const double MinPageWidth = 480;

    private AssistantPanelViewModel? _assistant;

    // The width the user dragged to: a narrow window squeezes the panel, a wider one gives this width back.
    private double _preferredAssistantWidth = 420;

    public MainWindow()
    {
        InitializeComponent();
        AssistantResizeGrip.DragDelta += OnAssistantGripDragDelta;
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_assistant is not null)
        {
            _assistant.PropertyChanged -= OnAssistantPropertyChanged;
        }

        _assistant = (DataContext as MainWindowViewModel)?.Assistant;
        if (_assistant is not null)
        {
            _assistant.PropertyChanged += OnAssistantPropertyChanged;
        }
    }

    protected override void OnSizeChanged(SizeChangedEventArgs e)
    {
        base.OnSizeChanged(e);
        AssistantHost.Width = ClampAssistantWidth(_preferredAssistantWidth);
    }

    // The grip moves with the panel's left edge, so each delta is relative to its last position.
    private void OnAssistantGripDragDelta(object? sender, VectorEventArgs e)
    {
        _preferredAssistantWidth = ClampAssistantWidth(AssistantHost.Width - e.Vector.X);
        AssistantHost.Width = _preferredAssistantWidth;
    }

    // The page keeps at least MinPageWidth beside the rail and the strip; the panel never gets narrower than its minimum.
    private double ClampAssistantWidth(double width)
    {
        double roomLeft = Bounds.Width - Rail.Bounds.Width - AssistantStrip.Bounds.Width - MinPageWidth;
        return Math.Clamp(width, MinAssistantWidth, Math.Max(MinAssistantWidth, Math.Min(MaxAssistantWidth, roomLeft)));
    }

    private void OnAssistantPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AssistantPanelViewModel.IsOpen) || _assistant is not { IsOpen: false })
        {
            return;
        }

        // Keyboard focus must not stay in the hidden panel: hand it to the button that reopens it.
        if (AssistantHost.IsKeyboardFocusWithin || FocusManager?.GetFocusedElement() is null)
        {
            AssistantToggle.Focus();
        }
    }
}
