using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Application.Tasks;

public static class TaskMapping
{
    public static TaskDto ToDto(TaskItem task)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var overdue = task.DueDate is DateOnly due
            && due < today
            && task.Status != TaskItemStatus.Done;

        return new TaskDto(
            task.Id,
            task.ProjectId,
            task.Project?.Name ?? string.Empty,
            task.Title,
            task.Description,
            task.Status,
            task.Priority,
            task.DueDate,
            overdue,
            task.CreatedAt,
            task.UpdatedAt);
    }
}
