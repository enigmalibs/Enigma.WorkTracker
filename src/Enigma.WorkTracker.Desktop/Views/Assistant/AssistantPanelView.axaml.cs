using System;
using System.Collections.Specialized;
using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;

namespace Enigma.WorkTracker.Desktop.Views.Assistant;

/// <summary>
/// View logic only: Enter sends, Shift+Enter breaks the line, the chat follows its last message, and opening the panel
/// focuses the input box.
/// </summary>
public partial class AssistantPanelView : UserControl
{
    private AssistantPanelViewModel? _viewModel;
    private ChatMessageViewModel? _lastMessage;

    public AssistantPanelView()
    {
        InitializeComponent();
        InputBox.AddHandler(KeyDownEvent, OnInputKeyDown, RoutingStrategies.Tunnel);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        Track(DataContext as AssistantPanelViewModel);
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        Track(DataContext as AssistantPanelViewModel);
        ScrollToEnd();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        Track(null);
        base.OnDetachedFromVisualTree(e);
    }

    private void OnInputKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            return;
        }

        e.Handled = true;
        if (_viewModel?.SendCommand.CanExecute(null) == true)
        {
            _viewModel.SendCommand.Execute(null);
        }
    }

    private void Track(AssistantPanelViewModel? viewModel)
    {
        if (ReferenceEquals(viewModel, _viewModel))
        {
            return;
        }

        if (_viewModel is not null)
        {
            _viewModel.Messages.CollectionChanged -= OnMessagesChanged;
            _viewModel.InputFocusRequested -= OnInputFocusRequested;
        }

        _viewModel = viewModel;
        if (_viewModel is not null)
        {
            _viewModel.Messages.CollectionChanged += OnMessagesChanged;
            _viewModel.InputFocusRequested += OnInputFocusRequested;
        }

        FollowLastMessage();
    }

    private void OnMessagesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        FollowLastMessage();
        ScrollToEnd();
    }

    private void FollowLastMessage()
    {
        ChatMessageViewModel? last = _viewModel is { Messages.Count: > 0 } viewModel ? viewModel.Messages[^1] : null;
        if (ReferenceEquals(last, _lastMessage))
        {
            return;
        }

        if (_lastMessage is not null)
        {
            _lastMessage.PropertyChanged -= OnLastMessageChanged;
        }

        _lastMessage = last;
        if (_lastMessage is not null)
        {
            _lastMessage.PropertyChanged += OnLastMessageChanged;
        }
    }

    private void OnLastMessageChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChatMessageViewModel.Text) or nameof(ChatMessageViewModel.ShowsMarkdown) or nameof(ChatMessageViewModel.Question))
        {
            ScrollToEnd();
        }
    }

    private void OnInputFocusRequested(object? sender, EventArgs e)
    {
        FocusInputAtEnd();

        // A hidden panel is not laid out: the chat may have grown while it was closed.
        ScrollToEnd();
    }

    // After the binding has written the text: the user goes on typing after a drafted prompt.
    private void FocusInputAtEnd() => Dispatcher.UIThread.Post(
        () =>
        {
            InputBox.Focus();
            InputBox.CaretIndex = InputBox.Text?.Length ?? 0;
        },
        DispatcherPriority.Background);

    // After layout, so the new height is known.
    private void ScrollToEnd() => Dispatcher.UIThread.Post(() => MessagesScroller.ScrollToEnd(), DispatcherPriority.Background);
}
