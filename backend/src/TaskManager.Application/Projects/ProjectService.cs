using TaskManager.Application.Abstractions;
using TaskManager.Application.Common;
using TaskManager.Domain.Entities;

namespace TaskManager.Application.Projects;

public sealed class ProjectService(IProjectRepository projects)
{
    public Task<PagedResult<ProjectDto>> ListAsync(Guid ownerId, ProjectQuery query, CancellationToken cancellationToken)
    {
        var (page, pageSize) = Normalize(query.Page, query.PageSize, 12);
        return projects.ListAsync(ownerId, new ProjectListCriteria(query.Search, page, pageSize), cancellationToken);
    }

    public async Task<ProjectDto> GetAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        return await projects.GetAsync(id, ownerId, cancellationToken)
            ?? throw new NotFoundException("Project was not found.");
    }

    public async Task<ProjectDto> CreateAsync(Guid ownerId, ProjectRequest request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var project = new Project
        {
            OwnerId = ownerId,
            Name = request.Name.Trim(),
            Description = Clean(request.Description),
            CreatedAt = now,
            UpdatedAt = now
        };

        await projects.AddAsync(project, cancellationToken);
        await projects.SaveChangesAsync(cancellationToken);
        return ToDto(project, taskCount: 0, openTaskCount: 0);
    }

    public async Task<ProjectDto> UpdateAsync(Guid ownerId, Guid id, ProjectRequest request, CancellationToken cancellationToken)
    {
        var project = await projects.FindAsync(id, ownerId, cancellationToken)
            ?? throw new NotFoundException("Project was not found.");

        project.Name = request.Name.Trim();
        project.Description = Clean(request.Description);
        project.UpdatedAt = DateTime.UtcNow;
        await projects.SaveChangesAsync(cancellationToken);

        return await GetAsync(ownerId, project.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid ownerId, Guid id, CancellationToken cancellationToken)
    {
        var project = await projects.FindAsync(id, ownerId, cancellationToken)
            ?? throw new NotFoundException("Project was not found.");

        projects.Remove(project);
        await projects.SaveChangesAsync(cancellationToken);
    }

    private static (int Page, int PageSize) Normalize(int page, int pageSize, int fallbackSize)
    {
        var normalizedPage = page < 1 ? 1 : page;
        var normalizedSize = pageSize < 1 ? fallbackSize : Math.Min(pageSize, 50);
        return (normalizedPage, normalizedSize);
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ProjectDto ToDto(Project project, int taskCount, int openTaskCount) =>
        new(project.Id, project.Name, project.Description, taskCount, openTaskCount, project.CreatedAt, project.UpdatedAt);
}
