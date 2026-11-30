namespace TaskManager.Application.Projects;

public sealed record ProjectRequest(string Name, string? Description);

public sealed record ProjectDto(
    Guid Id,
    string Name,
    string? Description,
    int TaskCount,
    int OpenTaskCount,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed class ProjectQuery
{
    public string? Search { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 12;
}

public sealed record ProjectListCriteria(string? Search, int Page, int PageSize);
