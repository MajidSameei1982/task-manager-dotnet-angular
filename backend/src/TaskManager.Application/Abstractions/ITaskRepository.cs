using TaskManager.Application.Tasks;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface ITaskRepository
{
    Task<TaskItem?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    Task<(IReadOnlyList<TaskItem> Items, int Total)> ListAsync(
        Guid ownerId,
        TaskListCriteria criteria,
        CancellationToken cancellationToken);

    Task<TaskSummary> SummaryAsync(Guid ownerId, Guid? projectId, CancellationToken cancellationToken);

    Task AddAsync(TaskItem task, CancellationToken cancellationToken);

    void Remove(TaskItem task);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
