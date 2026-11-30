using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Tasks;

public sealed class TaskService(ITaskRepository tasks, IProjectRepository projects)
{
    public async Task<PagedResult<TaskDto>> ListAsync(Guid ownerId, TaskQuery query, CancellationToken cancellationToken)
    {
        var (page, pageSize) = Normalize(query.Page, query.PageSize, 8);
        var (items, total) = await tasks.ListAsync(
            ownerId,
            new TaskListCriteria(
                query.ProjectId,
                query.Status,
                query.Priority,
                query.Search,
                query.Overdue,
                page,
                pageSize,
                query.SortBy,
                query.SortDir),
            cancellationToken);

        return new PagedResult<TaskDto>(items.Select(TaskMapping.ToDto).ToList(), page, pageSize, total);
    }

    public Task<TaskSummary> SummaryAsync(Guid ownerId, Guid? projectId, CancellationToken cancellationToken) =>
        tasks.SummaryAsync(ownerId, projectId, cancellationToken);

    public async Task<TaskDto> GetAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, ownerId, cancellationToken)
            ?? throw new NotFoundException("Task was not found.");
        return TaskMapping.ToDto(task);
    }

    public async Task<TaskDto> CreateAsync(Guid ownerId, TaskRequest request, CancellationToken cancellationToken)
    {
        var project = await projects.FindAsync(request.ProjectId, ownerId, cancellationToken)
            ?? throw new NotFoundException("Project was not found.");

        var now = DateTime.UtcNow;
        var task = new TaskItem
        {
            ProjectId = project.Id,
            Project = project,
            Title = request.Title.Trim(),
            Description = Clean(request.Description),
            Status = request.Status,
            Priority = request.Priority,
            DueDate = request.DueDate,
            CreatedAt = now,
            UpdatedAt = now
        };

        await tasks.AddAsync(task, cancellationToken);
        await tasks.SaveChangesAsync(cancellationToken);
        return TaskMapping.ToDto(task);
    }

    public async Task<TaskDto> UpdateAsync(Guid ownerId, Guid id, TaskRequest request, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, ownerId, cancellationToken)
            ?? throw new NotFoundException("Task was not found.");

        if (task.ProjectId != request.ProjectId)
        {
            var project = await projects.FindAsync(request.ProjectId, ownerId, cancellationToken)
                ?? throw new NotFoundException("Project was not found.");
            task.ProjectId = project.Id;
            task.Project = project;
        }

        task.Title = request.Title.Trim();
        task.Description = Clean(request.Description);
        task.Status = request.Status;
        task.Priority = request.Priority;
        task.DueDate = request.DueDate;
        task.UpdatedAt = DateTime.UtcNow;
        await tasks.SaveChangesAsync(cancellationToken);
        return TaskMapping.ToDto(task);
    }

    public async Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        var task = await tasks.FindAsync(id, ownerId, cancellationToken)
            ?? throw new NotFoundException("Task was not found.");

        tasks.Remove(task);
        await tasks.SaveChangesAsync(cancellationToken);
    }

    private static (int Page, int PageSize) Normalize(int page, int pageSize, int fallbackSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedSize = pageSize < 1 ? fallbackSize : Math.Min(pageSize, 50);
        return (normalizedPage, normalizedSize);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
