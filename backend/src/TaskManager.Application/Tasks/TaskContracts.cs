using TaskManager.Domain.Enums;

namespace TaskManager.Application.Tasks;

public sealed record TaskRequest(
    Guid ProjectId,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate);

public sealed record TaskDto(
    Guid Id,
    Guid ProjectId,
    string ProjectName,
    string Title,
    string? Description,
    TaskItemStatus Status,
    TaskPriority Priority,
    DateOnly? DueDate,
    bool IsOverdue,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record TaskSummary(int Total, int Todo, int InProgress, int Done, int Overdue);

public sealed class TaskQuery
{
    public Guid? ProjectId { get; set; }

    public TaskItemStatus? Status { get; set; }

    public TaskPriority? Priority { get; set; }

    public string? Search { get; set; }

    public bool? Overdue { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 8;

    public string SortBy { get; set; } = "dueDate";

    public string SortDir { get; set; } = "asc";
}

public sealed record TaskListCriteria(
    Guid? ProjectId,
    TaskItemStatus? Status,
    TaskPriority? Priority,
    string? Search,
    bool? Overdue,
    int Page,
    int PageSize,
    string? SortBy,
    string? SortDir);
