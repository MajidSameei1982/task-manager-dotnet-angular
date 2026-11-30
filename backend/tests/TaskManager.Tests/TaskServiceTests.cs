using TaskManager.Application.Common;
using TaskManager.Application.Projects;
using TaskManager.Application.Tasks;
using TaskManager.Domain.Enums;

namespace TaskManager.Tests;

public class TaskServiceTests
{
    [Fact]
    public async Task Create_rejects_a_project_owned_by_someone_else()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var other = await services.RegisterAsync("other@example.com");
        var foreign = await services.Projects.CreateAsync(other, new ProjectRequest("Foreign", null), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(() =>
            services.Tasks.CreateAsync(owner, Request(foreign.Id, "Nope"), CancellationToken.None));
    }

    [Fact]
    public async Task List_filters_by_status_priority_search_overdue_and_project()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var portal = await services.Projects.CreateAsync(owner, new ProjectRequest("Portal", null), CancellationToken.None);
        var harbor = await services.Projects.CreateAsync(owner, new ProjectRequest("Harbor", null), CancellationToken.None);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await services.Tasks.CreateAsync(owner, Request(portal.Id, "Late lighthouse", TaskItemStatus.Todo, TaskPriority.High, today.AddDays(-2)), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(portal.Id, "Soon", TaskItemStatus.InProgress, TaskPriority.Medium, today.AddDays(3)), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(portal.Id, "Finished late", TaskItemStatus.Done, TaskPriority.Low, today.AddDays(-5)), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(harbor.Id, "Harbor note", TaskItemStatus.Todo, TaskPriority.Low, today.AddDays(1)), CancellationToken.None);

        var overdue = await services.Tasks.ListAsync(owner, new TaskQuery { Overdue = true }, CancellationToken.None);
        var inProgress = await services.Tasks.ListAsync(owner, new TaskQuery { Status = TaskItemStatus.InProgress }, CancellationToken.None);
        var high = await services.Tasks.ListAsync(owner, new TaskQuery { Priority = TaskPriority.High }, CancellationToken.None);
        var search = await services.Tasks.ListAsync(owner, new TaskQuery { Search = "LIGHTHOUSE" }, CancellationToken.None);
        var byProject = await services.Tasks.ListAsync(owner, new TaskQuery { ProjectId = harbor.Id }, CancellationToken.None);

        Assert.Single(overdue.Items);
        Assert.Equal("Late lighthouse", overdue.Items[0].Title);
        Assert.True(overdue.Items[0].IsOverdue);
        Assert.Equal("Soon", Assert.Single(inProgress.Items).Title);
        Assert.Equal("Late lighthouse", Assert.Single(high.Items).Title);
        Assert.Equal("Late lighthouse", Assert.Single(search.Items).Title);
        Assert.Equal("Harbor note", Assert.Single(byProject.Items).Title);
    }

    [Fact]
    public async Task List_paginates_and_sorts_due_dates_with_empty_dates_last()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var project = await services.Projects.CreateAsync(owner, new ProjectRequest("Portal", null), CancellationToken.None);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await services.Tasks.CreateAsync(owner, Request(project.Id, "Later", due: today.AddDays(5)), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(project.Id, "Undated", due: null), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(project.Id, "Sooner", due: today.AddDays(1)), CancellationToken.None);

        var page = await services.Tasks.ListAsync(owner, new TaskQuery { Page = 1, PageSize = 2, SortBy = "dueDate", SortDir = "asc" }, CancellationToken.None);
        var next = await services.Tasks.ListAsync(owner, new TaskQuery { Page = 2, PageSize = 2, SortBy = "dueDate", SortDir = "asc" }, CancellationToken.None);

        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(["Sooner", "Later"], page.Items.Select(task => task.Title).ToArray());
        Assert.Equal("Undated", Assert.Single(next.Items).Title);
    }

    [Fact]
    public async Task Update_moves_a_task_between_owned_projects_and_delete_removes_it()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var first = await services.Projects.CreateAsync(owner, new ProjectRequest("First", null), CancellationToken.None);
        var second = await services.Projects.CreateAsync(owner, new ProjectRequest("Second", null), CancellationToken.None);
        var created = await services.Tasks.CreateAsync(owner, Request(first.Id, "  Draft  "), CancellationToken.None);

        Assert.Equal("Draft", created.Title);
        Assert.Equal("First", created.ProjectName);

        var updated = await services.Tasks.UpdateAsync(
            owner,
            created.Id,
            Request(second.Id, "Ready", TaskItemStatus.Done, TaskPriority.Urgent, DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2)),
            CancellationToken.None);

        Assert.Equal(second.Id, updated.ProjectId);
        Assert.Equal("Second", updated.ProjectName);
        Assert.Equal(TaskItemStatus.Done, updated.Status);
        Assert.False(updated.IsOverdue);

        await services.Tasks.DeleteAsync(owner, created.Id, CancellationToken.None);
        await Assert.ThrowsAsync<NotFoundException>(() => services.Tasks.GetAsync(owner, created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Summary_counts_open_and_overdue_work_and_project_delete_cascades()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var project = await services.Projects.CreateAsync(owner, new ProjectRequest("Portal", null), CancellationToken.None);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await services.Tasks.CreateAsync(owner, Request(project.Id, "Todo", TaskItemStatus.Todo, TaskPriority.High, today.AddDays(-1)), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(project.Id, "Doing", TaskItemStatus.InProgress, TaskPriority.Medium, today.AddDays(2)), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(project.Id, "Done", TaskItemStatus.Done, TaskPriority.Low, today.AddDays(-4)), CancellationToken.None);

        var summary = await services.Tasks.SummaryAsync(owner, project.Id, CancellationToken.None);
        var listed = await services.Projects.GetAsync(owner, project.Id, CancellationToken.None);

        Assert.Equal(3, summary.Total);
        Assert.Equal(1, summary.Todo);
        Assert.Equal(1, summary.InProgress);
        Assert.Equal(1, summary.Done);
        Assert.Equal(1, summary.Overdue);
        Assert.Equal(3, listed.TaskCount);
        Assert.Equal(2, listed.OpenTaskCount);

        await services.Projects.DeleteAsync(owner, project.Id, CancellationToken.None);
        var remaining = await services.Tasks.ListAsync(owner, new TaskQuery(), CancellationToken.None);
        Assert.Equal(0, remaining.TotalCount);
    }

    [Fact]
    public async Task Page_size_is_clamped()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var project = await services.Projects.CreateAsync(owner, new ProjectRequest("Portal", null), CancellationToken.None);
        await services.Tasks.CreateAsync(owner, Request(project.Id, "Only"), CancellationToken.None);

        var page = await services.Tasks.ListAsync(owner, new TaskQuery { Page = -3, PageSize = 500 }, CancellationToken.None);

        Assert.Equal(1, page.Page);
        Assert.Equal(50, page.PageSize);
        Assert.Single(page.Items);
    }

    private static TaskRequest Request(
        Guid projectId,
        string title,
        TaskItemStatus status = TaskItemStatus.Todo,
        TaskPriority priority = TaskPriority.Medium,
        DateOnly? due = null) =>
        new(projectId, title, "  ", status, priority, due);
}
