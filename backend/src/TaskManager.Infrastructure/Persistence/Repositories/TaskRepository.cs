using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Tasks;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public sealed class TaskRepository(AppDbContext db) : ITaskRepository
{
    public Task<TaskItem?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        db.Tasks
            .Include(task => task.Project)
            .FirstOrDefaultAsync(task => task.Id == id && task.Project.OwnerId == ownerId, cancellationToken);

    public async Task<(IReadOnlyList<TaskItem> Items, int Total)> ListAsync(
        Guid ownerId,
        TaskListCriteria criteria,
        CancellationToken cancellationToken)
    {
        var query = db.Tasks.AsNoTracking()
            .Include(task => task.Project)
            .Where(task => task.Project.OwnerId == ownerId);

        if (criteria.ProjectId is Guid projectId)
        {
            query = query.Where(task => task.ProjectId == projectId);
        }

        if (criteria.Status is TaskItemStatus status)
        {
            query = query.Where(task => task.Status == status);
        }

        if (criteria.Priority is TaskPriority priority)
        {
            query = query.Where(task => task.Priority == priority);
        }

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var term = criteria.Search.Trim().ToLower();
            query = query.Where(task =>
                task.Title.ToLower().Contains(term) ||
                (task.Description != null && task.Description.ToLower().Contains(term)));
        }

        if (criteria.Overdue == true)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            query = query.Where(task =>
                task.DueDate != null &&
                task.DueDate < today &&
                task.Status != TaskItemStatus.Done);
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await Order(query, criteria.SortBy, criteria.SortDir)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    public async Task<TaskSummary> SummaryAsync(Guid ownerId, Guid? projectId, CancellationToken cancellationToken)
    {
        var query = db.Tasks.AsNoTracking().Where(task => task.Project.OwnerId == ownerId);
        if (projectId is Guid id)
        {
            query = query.Where(task => task.ProjectId == id);
        }

        var rows = await query
            .Select(task => new { task.Status, task.DueDate })
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        return new TaskSummary(
            rows.Count,
            rows.Count(row => row.Status == TaskItemStatus.Todo),
            rows.Count(row => row.Status == TaskItemStatus.InProgress),
            rows.Count(row => row.Status == TaskItemStatus.Done),
            rows.Count(row => row.DueDate is DateOnly due && due < today && row.Status != TaskItemStatus.Done));
    }

    public Task AddAsync(TaskItem task, CancellationToken cancellationToken) =>
        db.Tasks.AddAsync(task, cancellationToken).AsTask();

    public void Remove(TaskItem task) => db.Tasks.Remove(task);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(db, cancellationToken);

    private static IOrderedQueryable<TaskItem> Order(IQueryable<TaskItem> query, string? sortBy, string? sortDir)
    {
        var descending = string.Equals(sortDir, "desc", StringComparison.OrdinalIgnoreCase);
        return (sortBy ?? "dueDate").Replace("_", string.Empty, StringComparison.Ordinal).ToLowerInvariant() switch
        {
            "priority" => descending
                ? query.OrderByDescending(task => task.Priority).ThenBy(task => task.Title)
                : query.OrderBy(task => task.Priority).ThenBy(task => task.Title),
            "title" => descending
                ? query.OrderByDescending(task => task.Title)
                : query.OrderBy(task => task.Title),
            "createdat" => descending
                ? query.OrderByDescending(task => task.CreatedAt)
                : query.OrderBy(task => task.CreatedAt),
            _ => descending
                ? query.OrderBy(task => task.DueDate == null).ThenByDescending(task => task.DueDate).ThenBy(task => task.Title)
                : query.OrderBy(task => task.DueDate == null).ThenBy(task => task.DueDate).ThenBy(task => task.Title)
        };
    }
}
