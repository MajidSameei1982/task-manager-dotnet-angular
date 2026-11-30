using TaskManager.Application.Common;
using TaskManager.Application.Projects;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Abstractions;

public interface IProjectRepository
{
    Task<Project?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    Task<ProjectDto?> GetAsync(Guid id, Guid ownerId, CancellationToken cancellationToken);

    Task<PagedResult<ProjectDto>> ListAsync(Guid ownerId, ProjectListCriteria criteria, CancellationToken cancellationToken);

    Task AddAsync(Project project, CancellationToken cancellationToken);

    void Remove(Project project);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
