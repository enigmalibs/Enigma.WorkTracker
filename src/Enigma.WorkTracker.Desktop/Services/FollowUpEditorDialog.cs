using System;
using System.ComponentModel;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Services;
using Enigma.WorkTracker.Desktop.ViewModels.FollowUps;
using Enigma.WorkTracker.Desktop.Views.FollowUps;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Desktop.Services;

/// <summary>Default <see cref="IFollowUpEditorDialog"/> over the window's <see cref="ContentDialog"/>.</summary>
public sealed class FollowUpEditorDialog : IFollowUpEditorDialog
{
    private readonly IContentDialogService _dialogs;
    private readonly IFollowUpService _followUps;
    private readonly IServiceProvider _services;
    private readonly IUserFeedback _feedback;

    public FollowUpEditorDialog(IContentDialogService dialogs, IFollowUpService followUps, IServiceProvider services, IUserFeedback feedback)
    {
        _dialogs = dialogs;
        _followUps = followUps;
        _services = services;
        _feedback = feedback;
    }

    public async Task<bool> ShowCreateAsync(Guid topicId, CancellationToken cancellationToken = default)
    {
        try
        {
            FollowUpEditorViewModel editor = await CreateEditorAsync(null, topicId, cancellationToken);
            FollowUpEditorView view = CreateView(editor);
            while (await ShowAsync(editor, view, "New follow-up", "Create", secondaryButtonText: null) == DialogResult.Primary)
            {
                try
                {
                    await _followUps.CreateAsync(editor.ToDraft(), cancellationToken);
                    return true;
                }
                catch (DomainValidationException exception)
                {
                    // The dialog always closes on its primary button: it opens again with the values and the reason.
                    editor.Error = exception.Message;
                }
            }

            return false;
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The follow-up could not be created: {exception.Message}", exception);
            return false;
        }
    }

    public async Task<bool> ShowEditAsync(Guid followUpId, CancellationToken cancellationToken = default)
    {
        try
        {
            FollowUp? followUp = await _followUps.GetAsync(followUpId, cancellationToken);
            if (followUp is null)
            {
                _feedback.Error("The follow-up no longer exists.");
                return false;
            }

            FollowUpEditorViewModel editor = await CreateEditorAsync(followUp, followUp.TopicId, cancellationToken);
            FollowUpEditorView view = CreateView(editor);
            while (true)
            {
                DialogResult result = await ShowAsync(editor, view, "Edit follow-up", "Save", secondaryButtonText: "Delete");
                if (result == DialogResult.Primary)
                {
                    try
                    {
                        await _followUps.UpdateAsync(followUpId, editor.ToDraft(), cancellationToken);
                        return true;
                    }
                    catch (DomainValidationException exception)
                    {
                        editor.Error = exception.Message;
                        continue;
                    }
                }

                if (result == DialogResult.Secondary
                    && await _feedback.ConfirmAsync("Delete follow-up", $"Delete follow-up \"{followUp.Title}\"? This cannot be undone.", "Delete"))
                {
                    await _followUps.DeleteAsync(followUpId, cancellationToken);
                    return true;
                }

                return false;
            }
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _feedback.Error($"The follow-up could not be saved: {exception.Message}", exception);
            return false;
        }
    }

    private async Task<FollowUpEditorViewModel> CreateEditorAsync(FollowUp? existing, Guid topicId, CancellationToken cancellationToken)
    {
        FollowUpEditorViewModel editor = _services.GetRequiredService<FollowUpEditorViewModel>();
        await editor.InitializeAsync(existing, topicId, cancellationToken);
        return editor;
    }

    private FollowUpEditorView CreateView(FollowUpEditorViewModel editor)
    {
        FollowUpEditorView view = _services.GetRequiredService<FollowUpEditorView>();
        view.DataContext = editor;
        return view;
    }

    private async Task<DialogResult> ShowAsync(FollowUpEditorViewModel editor, FollowUpEditorView view, string title, string primaryButtonText, string? secondaryButtonText)
    {
        ContentDialog? host = null;

        void OnEditorChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (host is not null && e.PropertyName == nameof(FollowUpEditorViewModel.IsValid))
            {
                host.IsPrimaryButtonEnabled = editor.IsValid;
            }
        }

        editor.PropertyChanged += OnEditorChanged;
        try
        {
            // Only the content and the buttons are configured: the size bounds are set once on the host.
            return await _dialogs.ShowAsync(dialog =>
            {
                host = dialog;
                dialog.Title = title;
                dialog.Content = view;
                dialog.PrimaryButtonText = primaryButtonText;
                dialog.SecondaryButtonText = secondaryButtonText;
                dialog.CloseButtonText = "Cancel";
                dialog.DefaultButton = DefaultButton.Primary;
                dialog.IsPrimaryButtonEnabled = editor.IsValid;
            });
        }
        finally
        {
            editor.PropertyChanged -= OnEditorChanged;
        }
    }
}
