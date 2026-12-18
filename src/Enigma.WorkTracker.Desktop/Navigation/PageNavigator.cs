using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.Avalonia.Desktop.Services;
using Enigma.WorkTracker.Desktop.ViewModels.Assistant;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Enigma.WorkTracker.Desktop.Navigation;

/// <summary>Default <see cref="IPageNavigator"/> over the Enigma <see cref="INavigationService"/>.</summary>
public sealed class PageNavigator : IPageNavigator
{
    private readonly INavigationService _navigation;
    private readonly IServiceProvider _services;
    private readonly IInfoBarService _infoBar;
    private readonly ILogger<PageNavigator> _logger;
    private readonly Dictionary<AppPage, NavigationItem> _items = [];

    public PageNavigator(
        INavigationService navigation,
        IServiceProvider services,
        IInfoBarService infoBar,
        ILogger<PageNavigator> logger)
    {
        _navigation = navigation;
        _services = services;
        _infoBar = infoBar;
        _logger = logger;
    }

    public void Initialize()
    {
        if (_items.Count > 0)
        {
            return;
        }

        _navigation.PageFactory = CreatePage;

        Add(AppPage.Dashboard, "Dashboard", PhosphorIcon.BellRinging, typeof(DashboardPageView), typeof(DashboardPageViewModel), footer: false);
        Add(AppPage.Projects, "Projects", PhosphorIcon.Folders, typeof(ProjectsPageView), typeof(ProjectsPageViewModel), footer: false);
        Add(AppPage.Settings, "Settings", PhosphorIcon.Gear, typeof(SettingsPageView), typeof(SettingsPageViewModel), footer: true);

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
    {
        TopicPageView page = _services.GetRequiredService<TopicPageView>();
        page.DataContext = _services.GetRequiredService<TopicPageViewModel>();
        _ = _navigation.NavigateToAsync(page, topicId);
    }

    public async Task OpenTaskEditorAsync(TaskEditorRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        TaskEditorPageViewModel viewModel = _services.GetRequiredService<TaskEditorPageViewModel>();
        if (!await viewModel.LoadAsync(request))
        {
            return;
        }

        TaskEditorPageView page = _services.GetRequiredService<TaskEditorPageView>();
        page.DataContext = viewModel;
        await _navigation.NavigateToAsync(page);
    }

    public async Task OpenFollowUpEditorAsync(FollowUpEditorRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        FollowUpEditorPageViewModel viewModel = _services.GetRequiredService<FollowUpEditorPageViewModel>();
        if (!await viewModel.LoadAsync(request))
        {
            return;
        }

        FollowUpEditorPageView page = _services.GetRequiredService<FollowUpEditorPageView>();
        page.DataContext = viewModel;
        await _navigation.NavigateToAsync(page);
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

    public void OpenAssistant(string suggestedPrompt)
    {
        _services.GetRequiredService<AssistantPanelViewModel>().Open(suggestedPrompt);
    }

    private void Add(AppPage page, string header, PhosphorIcon icon, Type pageType, Type viewModelType, bool footer)
    {
        NavigationItem item = new()
        {
            Header = header,
            IconData = PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry(),
            PageType = pageType,
            PageViewModelType = viewModelType,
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

    private Control CreatePage(NavigationItem item)
    {
        Control page = (Control)_services.GetRequiredService(item.PageType);
        page.DataContext = _services.GetRequiredService(item.PageViewModelType);
        return page;
    }

    private void OnNavigationFailed(object? sender, NavigationFailedEventArgs e)
    {
        _logger.LogError(e.Exception, "Navigation failed in phase {Phase}.", e.Phase);
        _ = _infoBar.ShowAsync(bar =>
        {
            bar.Title = "Navigation failed";
            bar.Message = e.Exception.Message;
            bar.Severity = InfoBarSeverity.Error;
        });
    }
}
