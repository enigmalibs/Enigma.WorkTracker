using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Threading;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.Services;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Enigma.WorkTracker.Desktop.Presentation;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Default <see cref="IPageNavigator"/> over the Enigma <see cref="INavigationService"/>.</summary>
public sealed class PageNavigator : IPageNavigator
{
    private readonly INavigationService _navigation;
    private readonly IPageFactory _pages;
    private readonly IUserFeedback _feedback;
    private readonly ILogger<PageNavigator> _logger;
    private readonly Dictionary<AppPage, NavigationItem> _items = [];

    public PageNavigator(
        INavigationService navigation,
        IPageFactory pages,
        IUserFeedback feedback,
        ILogger<PageNavigator> logger)
    {
        _navigation = navigation;
        _pages = pages;
        _feedback = feedback;
        _logger = logger;
    }

    public void Initialize()
    {
        if (_items.Count > 0)
        {
            return;
        }

        _navigation.PageFactory = item => _pages.Create(_items.First(entry => entry.Value == item).Key);

        Add(AppPage.Dashboard, "Dashboard", PhosphorIcon.BellRinging, footer: false);
        Add(AppPage.Projects, "Projects", PhosphorIcon.Folders, footer: false);
        Add(AppPage.Settings, "Settings", PhosphorIcon.Gear, footer: true);

        _navigation.NavigationFailed += OnNavigationFailed;
    }

    public void NavigateTo(AppPage page)
    {
        if (_items.TryGetValue(page, out NavigationItem? item))
        {
            _navigation.SelectedItem = item;
        }
    }

    public void OpenTopic(Guid topicId)
        => _navigation.NavigateToAsync(_pages.CreateTopic(), topicId).Observe(_feedback, "The topic could not be opened");

    public async Task OpenTaskEditorAsync(TaskEditorRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await _pages.CreateTaskEditorAsync(request, cancellationToken) is { } page)
        {
            await _navigation.NavigateToAsync(page);
        }
    }

    public async Task OpenFollowUpEditorAsync(FollowUpEditorRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (await _pages.CreateFollowUpEditorAsync(request, cancellationToken) is { } page)
        {
            await _navigation.NavigateToAsync(page);
        }
    }

    public void ReturnFromEditor(EditorOrigin origin, Guid topicId)
    {
        if (origin == EditorOrigin.Dashboard)
        {
            NavigateTo(AppPage.Dashboard);
        }
        else
        {
            OpenTopic(topicId);
        }
    }

    private void Add(AppPage page, string header, PhosphorIcon icon, bool footer)
    {
        NavigationItem item = new()
        {
            Header = header,
            IconData = PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry(),
        };
        _items[page] = item;
        if (footer)
        {
            _navigation.FooterItems.Add(item);
        }
        else
        {
            _navigation.Items.Add(item);
        }
    }

    private void OnNavigationFailed(object? sender, NavigationFailedEventArgs e)
    {
        _logger.LogError(e.Exception, "Navigation failed in phase {Phase}.", e.Phase);

        // Without the exception: it is logged above, with the phase.
        _feedback.Error(FailureText.Describe("The page could not be opened", e.Exception));
    }
}
