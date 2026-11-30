using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Application.Projects;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;

namespace TaskManager.Infrastructure.Persistence.Repositories;

public sealed class ProjectRepository(AppDbContext db) : IProjectRepository
{
    public Task<Project?> FindAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        db.Projects.FirstOrDefaultAsync(project => project.Id == id && project.OwnerId == ownerId, cancellationToken);

    public Task<ProjectDto?> GetAsync(Guid id, Guid ownerId, CancellationToken cancellationToken) =>
        db.Projects.AsNoTracking()
            .Where(project => project.Id == id && project.OwnerId == ownerId)
            .Select(project => new ProjectDto(
                project.Id,
                project.Name,
                project.Description,
                project.Tasks.Count(),
                project.Tasks.Count(task => task.Status != TaskItemStatus.Done),
                project.CreatedAt,
                project.UpdatedAt))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<PagedResult<ProjectDto>> ListAsync(
        Guid ownerId,
        ProjectListCriteria criteria,
        CancellationToken cancellationToken)
    {
        var query = db.Projects.AsNoTracking().Where(project => project.OwnerId == ownerId);

        if (!string.IsNullOrWhiteSpace(criteria.Search))
        {
            var term = criteria.Search.Trim().ToLower();
            query = query.Where(project =>
                project.Name.ToLower().Contains(term) ||
                (project.Description != null && project.Description.ToLower().Contains(term)));
        }

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(project => project.Name)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .Select(project => new ProjectDto(
                project.Id,
                project.Name,
                project.Description,
                project.Tasks.Count(),
                project.Tasks.Count(task => task.Status != TaskItemStatus.Done),
                project.CreatedAt,
                project.UpdatedAt))
            .ToListAsync(cancellationToken);

        return new PagedResult<ProjectDto>(items, criteria.Page, criteria.PageSize, total);
    }

    public Task AddAsync(Project project, CancellationToken cancellationToken) =>
        db.Projects.AddAsync(project, cancellationToken).AsTask();

    public void Remove(Project project) => db.Projects.Remove(project);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        DbSave.SaveAsync(db, cancellationToken);
}
