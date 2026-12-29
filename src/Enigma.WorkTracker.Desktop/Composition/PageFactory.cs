using System;
using System.Threading.Tasks;
using System.Threading;
using Avalonia.Controls;
using Enigma.WorkTracker.Desktop.Navigation;
using Enigma.WorkTracker.Desktop.ViewModels.Pages;
using Enigma.WorkTracker.Desktop.Views.Pages;
using Microsoft.Extensions.DependencyInjection;

namespace Enigma.WorkTracker.Desktop.Composition;

/// <summary>
/// Default <see cref="IPageFactory"/>: the pages come from the container. It is the one class that asks the
/// container by itself, because a page is made at each navigation; it belongs to the composition for that reason.
/// </summary>
public sealed class PageFactory : IPageFactory
{
    private readonly IServiceProvider _services;

    public PageFactory(IServiceProvider services) => _services = services;

    public Control Create(AppPage page) => page switch
    {
        AppPage.Dashboard => Create<DashboardPageView>(_services.GetRequiredService<DashboardPageViewModel>()),
        AppPage.Projects => Create<ProjectsPageView>(_services.GetRequiredService<ProjectsPageViewModel>()),
        AppPage.Settings => Create<SettingsPageView>(_services.GetRequiredService<SettingsPageViewModel>()),
        _ => throw new ArgumentOutOfRangeException(nameof(page), page, "The page has no view."),
    };

    public Control CreateTopic() => Create<TopicPageView>(_services.GetRequiredService<TopicPageViewModel>());

    public async Task<Control?> CreateTaskEditorAsync(TaskEditorRequest request, CancellationToken cancellationToken = default)
    {
        TaskEditorPageViewModel viewModel = _services.GetRequiredService<TaskEditorPageViewModel>();
        return await viewModel.LoadAsync(request, cancellationToken) ? Create<TaskEditorPageView>(viewModel) : null;
    }

    public async Task<Control?> CreateFollowUpEditorAsync(FollowUpEditorRequest request, CancellationToken cancellationToken = default)
    {
        FollowUpEditorPageViewModel viewModel = _services.GetRequiredService<FollowUpEditorPageViewModel>();
        return await viewModel.LoadAsync(request, cancellationToken) ? Create<FollowUpEditorPageView>(viewModel) : null;
    }

    private TView Create<TView>(object viewModel)
        where TView : Control
    {
        TView view = _services.GetRequiredService<TView>();
        view.DataContext = viewModel;
        return view;
    }
}
