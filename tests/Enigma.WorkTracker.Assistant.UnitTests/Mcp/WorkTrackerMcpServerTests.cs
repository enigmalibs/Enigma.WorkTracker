using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Enigma.WorkTracker.Assistant.Mcp;
using Enigma.WorkTracker.Assistant.Tools;
using Enigma.WorkTracker.Assistant.UnitTests.Fakes;
using Enigma.WorkTracker.Core.Domain;
using Enigma.WorkTracker.Core.Settings;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Xunit;

namespace Enigma.WorkTracker.Assistant.UnitTests.Mcp;

public sealed class WorkTrackerMcpServerTests : IAsyncLifetime
{
    private const string ListToolsRequest = """{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}""";

    private readonly RecordingLoggerFactory _logs = new();
    private WorkTrackerServices _services = null!;   // Set in InitializeAsync, before any test runs.
    private WorkTrackerMcpServer _server = null!;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync()
    {
        _services = await WorkTrackerServices.CreateAsync();
        _server = new WorkTrackerMcpServer(_services.Toolset, _services.Paths, _logs);
        await _server.StartAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        await _services.DisposeAsync();
    }

    private string Authorization()
    {
        using JsonDocument config = JsonDocument.Parse(File.ReadAllText(_server.McpConfigPath!));
        return config.RootElement.GetProperty("mcpServers").GetProperty("worktracker").GetProperty("headers").GetProperty("Authorization").GetString()!;
    }

    private async Task<McpClient> ConnectAsync()
    {
        HttpClientTransport transport = new(new HttpClientTransportOptions
        {
            Endpoint = _server.Endpoint!,
            TransportMode = HttpTransportMode.StreamableHttp,
            AdditionalHeaders = new Dictionary<string, string> { ["Authorization"] = Authorization() },
        });
        return await McpClient.CreateAsync(transport, cancellationToken: Ct);
    }

    private static HttpRequestMessage ListToolsPost(Uri endpoint)
    {
        HttpRequestMessage request = new(HttpMethod.Post, endpoint) { Content = new StringContent(ListToolsRequest, Encoding.UTF8, "application/json") };
        request.Headers.Accept.ParseAdd("application/json");
        request.Headers.Accept.ParseAdd("text/event-stream");
        return request;
    }

    private static string TextOf(CallToolResult result) => Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text;

    [Fact]
    public async Task Start_WritesTheToken_WhereOnlyTheOwnerCanReadIt()
    {
        Assert.SkipWhen(OperatingSystem.IsWindows(), "Windows has no Unix file modes.");
        string config = _server.McpConfigPath!;
        await _server.StopAsync(Ct);
        await File.WriteAllTextAsync(config, "left over by a crash", Ct);

        await _server.StartAsync(Ct);

        Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, OperatingSystem.IsWindows() ? UnixFileMode.None : File.GetUnixFileMode(config));
    }

    [Fact]
    public void Start_ListensOnLoopback_AndWritesTheConfigFile()
    {
        Assert.NotNull(_server.Endpoint);
        Assert.Equal("127.0.0.1", _server.Endpoint.Host);
        Assert.Equal("/mcp", _server.Endpoint.AbsolutePath);
        string configPath = Assert.IsType<string>(_server.McpConfigPath);
        Assert.Equal(Path.Combine(_services.Paths.AssistantDirectory, "mcp-config.json"), configPath);

        using JsonDocument config = JsonDocument.Parse(File.ReadAllText(configPath));
        JsonProperty root = Assert.Single(config.RootElement.EnumerateObject());
        Assert.Equal("mcpServers", root.Name);
        JsonProperty worktracker = Assert.Single(root.Value.EnumerateObject());
        Assert.Equal("worktracker", worktracker.Name);
        Assert.Equal(["type", "url", "headers"], worktracker.Value.EnumerateObject().Select(property => property.Name));
        Assert.Equal("http", worktracker.Value.GetProperty("type").GetString());
        Assert.Equal(_server.Endpoint.AbsoluteUri, worktracker.Value.GetProperty("url").GetString());
        JsonProperty header = Assert.Single(worktracker.Value.GetProperty("headers").EnumerateObject());
        Assert.Equal("Authorization", header.Name);
        Assert.Matches("^Bearer [A-Za-z0-9_-]{43}$", header.Value.GetString());
    }

    [Fact]
    public async Task NoToken_Is401()
    {
        using HttpClient http = new();

        using HttpResponseMessage response = await http.SendAsync(ListToolsPost(_server.Endpoint!), Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task WrongToken_Is401()
    {
        using HttpClient http = new();
        using HttpRequestMessage request = ListToolsPost(_server.Endpoint!);
        request.Headers.TryAddWithoutValidation("Authorization", Authorization() + "x");

        using HttpResponseMessage response = await http.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("evil.example")]
    [InlineData("127.0.0.1")]
    [InlineData("127.0.0.1:1")]
    public async Task WrongHostHeader_Is403_EvenWithTheToken(string host)
    {
        using HttpClient http = new();
        using HttpRequestMessage request = ListToolsPost(_server.Endpoint!);
        request.Headers.TryAddWithoutValidation("Authorization", Authorization());
        request.Headers.Host = host;

        using HttpResponseMessage response = await http.SendAsync(request, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task McpClient_ListsExactlyTheTwentyThreeTools()
    {
        await using McpClient client = await ConnectAsync();

        IList<McpClientTool> tools = await client.ListToolsAsync(cancellationToken: Ct);

        Assert.Equal(
            [
                "append_to_follow_up", "ask_user", "create_follow_up", "create_project", "create_task", "create_topic",
                "delete_follow_ups", "delete_project", "delete_tasks", "delete_topic", "get_follow_up", "get_reminders",
                "get_task", "get_topic", "list_follow_ups", "list_projects", "list_tags", "list_tasks", "save_pdf",
                "update_follow_up", "update_project", "update_task", "update_topic",
            ],
            tools.Select(tool => tool.Name).Order(StringComparer.Ordinal));
        Assert.Equal(23, tools.Count);
        Assert.All(tools, tool => Assert.False(string.IsNullOrWhiteSpace(tool.Description)));
    }

    [Fact]
    public async Task EveryToolParameter_HasADescription()
    {
        await using McpClient client = await ConnectAsync();

        IList<McpClientTool> tools = await client.ListToolsAsync(cancellationToken: Ct);

        foreach (McpClientTool tool in tools)
        {
            foreach (JsonProperty parameter in tool.JsonSchema.GetProperty("properties").EnumerateObject())
            {
                Assert.True(
                    parameter.Value.TryGetProperty("description", out JsonElement description) && !string.IsNullOrWhiteSpace(description.GetString()),
                    $"{tool.Name}.{parameter.Name} has no description.");
            }
        }
    }

    [Fact]
    public async Task TheCreateTools_RequireAKind_AndTheUpdateToolsDoNot()
    {
        await using McpClient client = await ConnectAsync();

        IList<McpClientTool> tools = await client.ListToolsAsync(cancellationToken: Ct);

        foreach (string name in new[] { "create_task", "create_follow_up" })
        {
            McpClientTool tool = Assert.Single(tools, tool => tool.Name == name);
            Assert.Contains("kind", tool.JsonSchema.GetProperty("required").EnumerateArray().Select(item => item.GetString()));
        }

        foreach (string name in new[] { "update_task", "update_follow_up" })
        {
            McpClientTool tool = Assert.Single(tools, tool => tool.Name == name);
            Assert.True(tool.JsonSchema.GetProperty("properties").TryGetProperty("kind", out _));
            Assert.DoesNotContain("kind", tool.JsonSchema.GetProperty("required").EnumerateArray().Select(item => item.GetString()));
        }
    }

    [Fact]
    public void KindHint_NamesEveryKind()
    {
        Assert.All(Enum.GetNames<ActivityKind>(), name => Assert.Contains(name, WorkTrackerMcpTools.KindHint, StringComparison.Ordinal));
    }

    [Fact]
    public async Task AskUser_TakesAnArrayOfOptions_AndTellsTheModelToEndItsTurn()
    {
        await using McpClient client = await ConnectAsync();

        CallToolResult result = await client.CallToolAsync(
            "ask_user",
            new Dictionary<string, object?>
            {
                ["question"] = "Delete these two tasks?",
                ["options"] = new[] { new Dictionary<string, object?> { ["label"] = "Delete them", ["description"] = "This cannot be undone." }, new Dictionary<string, object?> { ["label"] = "Keep them" } },
            },
            cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        Assert.Equal(AssistantQuestion.AskedResult, TextOf(result));
    }

    [Fact]
    public async Task AskUser_WithOneOption_IsAnErrorResult_TheModelCanFix()
    {
        await using McpClient client = await ConnectAsync();

        CallToolResult result = await client.CallToolAsync(
            "ask_user",
            new Dictionary<string, object?> { ["question"] = "Sure?", ["options"] = new[] { new Dictionary<string, object?> { ["label"] = "Yes" } }, ["multiSelect"] = true },
            cancellationToken: Ct);

        Assert.True(result.IsError);
        Assert.Contains("2 to 6 options", TextOf(result), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SavePdf_WhileFileAccessIsOff_IsAnErrorResult()
    {
        await using McpClient client = await ConnectAsync();

        CallToolResult result = await client.CallToolAsync("save_pdf", new Dictionary<string, object?> { ["htmlPath"] = "report.html", ["pdfPath"] = "report.pdf" }, cancellationToken: Ct);

        Assert.True(result.IsError);
        Assert.Equal(AssistantFileToolService.DisabledMessage, TextOf(result));
        Assert.Empty(_services.PdfConverter.Calls);
    }

    [Fact]
    public async Task SavePdf_InAppFolderMode_ReturnsTheSavedFile()
    {
        await _services.Settings.SaveAsync(new AppSettings { Assistant = new AssistantSettings { FileAccess = AssistantFileAccess.AppDirectory } }, Ct);
        Directory.CreateDirectory(_services.Paths.FilesDirectory);
        await File.WriteAllTextAsync(Path.Combine(_services.Paths.FilesDirectory, "report.html"), "<h1>Report</h1>", Ct);
        await using McpClient client = await ConnectAsync();

        CallToolResult result = await client.CallToolAsync("save_pdf", new Dictionary<string, object?> { ["htmlPath"] = "report.html", ["pdfPath"] = "report.pdf" }, cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        using JsonDocument json = JsonDocument.Parse(TextOf(result));
        Assert.Equal(Path.Combine(_services.Paths.FilesDirectory, "report.pdf"), json.RootElement.GetProperty("path").GetString());
        Assert.Equal(FakePdfConverter.Content.Length, json.RootElement.GetProperty("bytes").GetInt64());
    }

    [Fact]
    public async Task CreateTask_ReachesTheTaskService_WithItsPlace()
    {
        await using McpClient client = await ConnectAsync();
        Topic topic = await AddTopicAsync();

        CallToolResult result = await client.CallToolAsync(
            "create_task",
            new Dictionary<string, object?> { ["topicId"] = topic.Id.ToString("D"), ["title"] = "From the assistant", ["kind"] = "Meeting", ["priority"] = "high", ["tags"] = new[] { "ERP" } },
            cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        TaskItem task = Assert.Single(await _services.Tasks.GetAllAsync(cancellationToken: Ct));
        Assert.Equal(("From the assistant", TaskPriority.High, topic.Id, ActivityKind.Meeting), (task.Title, task.Priority, task.TopicId, task.Kind));
        Assert.Equal(["erp"], task.Tags);
        using JsonDocument json = JsonDocument.Parse(TextOf(result));
        Assert.Equal(task.Id.ToString("D"), json.RootElement.GetProperty("id").GetString());
        Assert.Equal("High", json.RootElement.GetProperty("priority").GetString());
        Assert.Equal("Migration", json.RootElement.GetProperty("topic").GetString());
        Assert.Equal("ERP", json.RootElement.GetProperty("project").GetString());
        Assert.False(json.RootElement.TryGetProperty("dueDate", out _));   // Nulls are left out.
    }

    [Fact]
    public async Task CreateProject_AndListProjects_GoThroughTheWorkspaceTools()
    {
        await using McpClient client = await ConnectAsync();

        CallToolResult created = await client.CallToolAsync("create_project", new Dictionary<string, object?> { ["name"] = "Marketing" }, cancellationToken: Ct);
        CallToolResult listed = await client.CallToolAsync("list_projects", new Dictionary<string, object?>(), cancellationToken: Ct);

        Assert.NotEqual(true, created.IsError);
        Project project = Assert.Single(await _services.Projects.GetAllAsync(cancellationToken: Ct));
        using JsonDocument json = JsonDocument.Parse(TextOf(listed));
        JsonElement item = Assert.Single(json.RootElement.GetProperty("items").EnumerateArray());
        Assert.Equal(project.Id.ToString("D"), item.GetProperty("id").GetString());
        Assert.Equal(1, json.RootElement.GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task UpdateTopic_RenamesArchivesAndMovesToAnotherProject_InOneCall()
    {
        await using McpClient client = await ConnectAsync();
        Topic topic = await AddTopicAsync();
        Project other = await _services.Projects.CreateAsync(new ProjectDraft { Name = "Website" }, Ct);

        CallToolResult result = await client.CallToolAsync(
            "update_topic",
            new Dictionary<string, object?> { ["topicId"] = topic.Id.ToString("D"), ["name"] = "Moved", ["archived"] = true, ["projectId"] = other.Id.ToString("D") },
            cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        Topic stored = (await _services.Topics.GetAsync(topic.Id, Ct))!;
        Assert.Equal(("Moved", true, other.Id), (stored.Name, stored.IsArchived, stored.ProjectId));
    }

    [Fact]
    public async Task UpdateProject_WithNothingToChange_IsAnErrorResult()
    {
        await using McpClient client = await ConnectAsync();
        Project project = await _services.Projects.CreateAsync(new ProjectDraft { Name = "Work" }, Ct);

        CallToolResult result = await client.CallToolAsync("update_project", new Dictionary<string, object?> { ["projectId"] = project.Id.ToString("D") }, cancellationToken: Ct);

        Assert.True(result.IsError);
        Assert.Equal("Nothing to change: give name, description, archived or position.", TextOf(result));
    }

    [Fact]
    public async Task CreateFollowUp_ApproximateDay_ComesBackWithItsPrecision()
    {
        await using McpClient client = await ConnectAsync();
        Topic topic = await AddTopicAsync();

        CallToolResult result = await client.CallToolAsync(
            "create_follow_up",
            new Dictionary<string, object?> { ["topicId"] = topic.Id.ToString("D"), ["title"] = "Workshop", ["occurredAt"] = "2026-11-20", ["kind"] = "Training", ["approximate"] = true },
            cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        using JsonDocument json = JsonDocument.Parse(TextOf(result));
        Assert.Equal("2026-11-20", json.RootElement.GetProperty("occurredAt").GetString());
        Assert.Equal("Approximate", json.RootElement.GetProperty("precision").GetString());
        Assert.Equal("Training", json.RootElement.GetProperty("kind").GetString());
    }

    [Fact]
    public async Task DeleteTasks_TakesAnArrayOfIds_Deletes_AndLogsOneLine()
    {
        await using McpClient client = await ConnectAsync();
        Topic topic = await AddTopicAsync();
        TaskItem first = await _services.Tasks.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "First" }, Ct);
        TaskItem second = await _services.Tasks.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "Second" }, Ct);
        TaskItem kept = await _services.Tasks.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "Kept" }, Ct);

        CallToolResult result = await client.CallToolAsync(
            "delete_tasks",
            new Dictionary<string, object?> { ["ids"] = new[] { first.Id.ToString("D"), second.Id.ToString("D") } },
            cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        Assert.Equal([kept.Id], (await _services.Tasks.GetAllAsync(cancellationToken: Ct)).Select(task => task.Id));
        using JsonDocument json = JsonDocument.Parse(TextOf(result));
        Assert.Equal(["First", "Second"], json.RootElement.GetProperty("deleted").EnumerateArray().Select(item => item.GetProperty("title").GetString()).Order(StringComparer.Ordinal));
        Assert.Empty(json.RootElement.GetProperty("notFound").EnumerateArray());
        string line = Assert.Single(_logs.Messages(LogLevel.Information, typeof(WorkTrackerMcpTools).FullName!));
        Assert.StartsWith("The assistant tool delete_tasks deleted 2 item(s)", line, StringComparison.Ordinal);
        Assert.Contains(first.Id.ToString("D"), line, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DeleteTopic_ReturnsTheCounts_AndLogsOneLine()
    {
        await using McpClient client = await ConnectAsync();
        Topic topic = await AddTopicAsync();
        await _services.Tasks.CreateAsync(new TaskDraft { TopicId = topic.Id, Title = "Goes" }, Ct);

        CallToolResult result = await client.CallToolAsync("delete_topic", new Dictionary<string, object?> { ["topicId"] = topic.Id.ToString("D") }, cancellationToken: Ct);

        Assert.NotEqual(true, result.IsError);
        using JsonDocument json = JsonDocument.Parse(TextOf(result));
        Assert.Equal(("Migration", 1, 1, 0), (json.RootElement.GetProperty("name").GetString(), json.RootElement.GetProperty("topics").GetInt32(), json.RootElement.GetProperty("tasks").GetInt32(), json.RootElement.GetProperty("followUps").GetInt32()));
        string line = Assert.Single(_logs.Messages(LogLevel.Information, typeof(WorkTrackerMcpTools).FullName!));
        Assert.Equal($"The assistant tool delete_topic deleted {topic.Id:D} with 1 topic(s), 1 task(s) and 0 follow-up(s).", line);
    }

    [Fact]
    public async Task InvalidStatus_IsAnErrorResult_ListingTheValidStatuses()
    {
        await using McpClient client = await ConnectAsync();

        CallToolResult result = await client.CallToolAsync("list_tasks", new Dictionary<string, object?> { ["status"] = "finished" }, cancellationToken: Ct);

        Assert.True(result.IsError);
        Assert.Equal("Unknown status 'finished'. Valid values: Idea, Todo, InProgress, Waiting, Blocked, ToTest, Done, Cancelled.", TextOf(result));
    }

    [Fact]
    public async Task UnexpectedFailures_AreAnErrorResult_ThatNamesNoFile()
    {
        await using McpClient client = await ConnectAsync();
        Topic topic = await AddTopicAsync();
        await _services.Store.DisposeAsync();
        Directory.Delete(Path.Combine(_services.Paths.RootDirectory, "data"), recursive: true);
        File.WriteAllText(Path.Combine(_services.Paths.RootDirectory, "data"), "not a directory");

        CallToolResult result = await client.CallToolAsync("create_task", new Dictionary<string, object?> { ["topicId"] = topic.Id.ToString("D"), ["title"] = "x", ["kind"] = "General" }, cancellationToken: Ct);

        Assert.True(result.IsError);
        Assert.Equal("The operation failed. The application's log has the details.", TextOf(result));
    }

    private async Task<Topic> AddTopicAsync()
    {
        Project project = await _services.Projects.CreateAsync(new ProjectDraft { Name = "ERP" }, Ct);
        return await _services.Topics.CreateAsync(new TopicDraft { ProjectId = project.Id, Name = "Migration" }, Ct);
    }

    [Fact]
    public async Task Stop_DeletesTheConfigFile_AndClearsTheEndpoint()
    {
        string configPath = _server.McpConfigPath!;
        Uri endpoint = _server.Endpoint!;

        await _server.StopAsync(Ct);

        Assert.False(File.Exists(configPath));
        Assert.Null(_server.Endpoint);
        Assert.Null(_server.McpConfigPath);
        using HttpClient http = new();
        await Assert.ThrowsAsync<HttpRequestException>(() => http.SendAsync(ListToolsPost(endpoint), Ct));
    }

    [Fact]
    public async Task EachStart_HasItsOwnPortAndToken()
    {
        string first = Authorization();
        await using WorkTrackerServices other = await WorkTrackerServices.CreateAsync();
        await using WorkTrackerMcpServer second = new(other.Toolset, other.Paths, NullLoggerFactory.Instance);
        await second.StartAsync(Ct);

        using JsonDocument config = JsonDocument.Parse(File.ReadAllText(second.McpConfigPath!));
        string secondToken = config.RootElement.GetProperty("mcpServers").GetProperty("worktracker").GetProperty("headers").GetProperty("Authorization").GetString()!;

        Assert.NotEqual(first, secondToken);
        Assert.NotEqual(_server.Endpoint!.Port, second.Endpoint!.Port);
    }

    // The desktop app starts and stops its host by blocking the UI thread (sync over async): nothing the
    // server awaits may need the caller's synchronization context.
    [Fact]
    public async Task Stop_CompletesWhileTheCallersContextIsBlocked()
    {
        Task stop = RunOnBlockedContext(() => _server.StopAsync(CancellationToken.None));

        Assert.Same(stop, await Task.WhenAny(stop, Task.Delay(TimeSpan.FromSeconds(15), Ct)));
        await stop;
        Assert.Null(_server.Endpoint);
    }

    [Fact]
    public async Task Start_CompletesWhileTheCallersContextIsBlocked()
    {
        await using WorkTrackerServices other = await WorkTrackerServices.CreateAsync();
        await using WorkTrackerMcpServer server = new(other.Toolset, other.Paths, NullLoggerFactory.Instance);

        Task start = RunOnBlockedContext(() => server.StartAsync(CancellationToken.None));

        Assert.Same(start, await Task.WhenAny(start, Task.Delay(TimeSpan.FromSeconds(15), Ct)));
        await start;
        Assert.NotNull(server.Endpoint);
    }

    private static Task RunOnBlockedContext(Func<Task> operation)
    {
        SynchronizationContext? previous = SynchronizationContext.Current;
        SynchronizationContext.SetSynchronizationContext(new BlockedContext());
        try
        {
            return operation();
        }
        finally
        {
            SynchronizationContext.SetSynchronizationContext(previous);
        }
    }

    [Fact]
    public async Task AFailedStart_IsSwallowed_AndLeavesNoEndpoint()
    {
        await using WorkTrackerServices other = await WorkTrackerServices.CreateAsync();
        File.WriteAllText(other.Paths.AssistantDirectory, "a file where the directory should be");
        await using WorkTrackerMcpServer server = new(other.Toolset, other.Paths, NullLoggerFactory.Instance);

        await server.StartAsync(Ct);

        Assert.Null(server.Endpoint);
        Assert.Null(server.McpConfigPath);
    }

    /// <summary>A UI thread blocked in <c>GetResult()</c>: work posted to it never runs.</summary>
    private sealed class BlockedContext : SynchronizationContext
    {
        public override void Post(SendOrPostCallback d, object? state)
        {
        }

        public override void Send(SendOrPostCallback d, object? state) => throw new NotSupportedException("The thread is blocked.");
    }
}
