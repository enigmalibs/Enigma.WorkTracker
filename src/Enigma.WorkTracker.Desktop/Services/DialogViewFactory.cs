using System;
using Avalonia.Controls;
using Enigma.WorkTracker.Desktop.ViewModels.Dialogs;
using Enigma.WorkTracker.Desktop.ViewModels.Exchange;
using Enigma.WorkTracker.Desktop.ViewModels.Projects;
using Enigma.WorkTracker.Desktop.Views.Dialogs;
using Enigma.WorkTracker.Desktop.Views.Exchange;
using Enigma.WorkTracker.Desktop.Views.Projects;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IDialogViewFactory"/>: the one list of the dialogs' views.</summary>
public sealed class DialogViewFactory : IDialogViewFactory
{
    public Control Create(object viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        Control view = viewModel switch
        {
            ProjectEditorViewModel => new ProjectEditorView(),
            TopicEditorViewModel => new TopicEditorView(),
            ExchangeDialogViewModel => new ExchangeDialogView(),
            AboutViewModel => new AboutView(),
            _ => throw new ArgumentException($"No dialog shows a {viewModel.GetType().Name}.", nameof(viewModel)),
        };
        view.DataContext = viewModel;
        return view;
    }
}
