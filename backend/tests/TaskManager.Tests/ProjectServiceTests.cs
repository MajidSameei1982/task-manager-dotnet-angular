using TaskManager.Application.Common;
using TaskManager.Application.Projects;

namespace TaskManager.Tests;

public class ProjectServiceTests
{
    [Fact]
    public async Task List_searches_and_paginates_only_the_owners_projects()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var other = await services.RegisterAsync("other@example.com");

        await services.Projects.CreateAsync(owner, new ProjectRequest("Alpha", "First"), CancellationToken.None);
        await services.Projects.CreateAsync(owner, new ProjectRequest("Beta", "Second"), CancellationToken.None);
        await services.Projects.CreateAsync(owner, new ProjectRequest("Gamma", null), CancellationToken.None);
        await services.Projects.CreateAsync(other, new ProjectRequest("Beta hidden", null), CancellationToken.None);

        var firstPage = await services.Projects.ListAsync(owner, new ProjectQuery { Page = 1, PageSize = 2 }, CancellationToken.None);
        var secondPage = await services.Projects.ListAsync(owner, new ProjectQuery { Page = 2, PageSize = 2 }, CancellationToken.None);
        var search = await services.Projects.ListAsync(owner, new ProjectQuery { Search = "BET" }, CancellationToken.None);

        Assert.Equal(3, firstPage.TotalCount);
        Assert.Equal(2, firstPage.TotalPages);
        Assert.Equal(["Alpha", "Beta"], firstPage.Items.Select(project => project.Name).ToArray());
        Assert.Equal(["Gamma"], secondPage.Items.Select(project => project.Name).ToArray());
        Assert.Single(search.Items);
        Assert.Equal("Beta", search.Items[0].Name);
    }

    [Fact]
    public async Task Update_trims_fields_and_delete_hides_the_project()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var created = await services.Projects.CreateAsync(owner, new ProjectRequest("  Portal  ", "   "), CancellationToken.None);

        Assert.Equal("Portal", created.Name);
        Assert.Null(created.Description);

        var updated = await services.Projects.UpdateAsync(owner, created.Id, new ProjectRequest("  Renamed  ", " Notes "), CancellationToken.None);
        Assert.Equal("Renamed", updated.Name);
        Assert.Equal("Notes", updated.Description);

        await services.Projects.DeleteAsync(owner, created.Id, CancellationToken.None);
        await Assert.ThrowsAsync<NotFoundException>(() => services.Projects.GetAsync(owner, created.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Another_user_cannot_read_a_project()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        var intruder = await services.RegisterAsync("intruder@example.com");
        var project = await services.Projects.CreateAsync(owner, new ProjectRequest("Secret", null), CancellationToken.None);

        await Assert.ThrowsAsync<NotFoundException>(() => services.Projects.GetAsync(intruder, project.Id, CancellationToken.None));
    }

    [Fact]
    public async Task Page_values_are_clamped()
    {
        using var services = new TestServices();
        var owner = await services.RegisterAsync("owner@example.com");
        await services.Projects.CreateAsync(owner, new ProjectRequest("Only", null), CancellationToken.None);

        var page = await services.Projects.ListAsync(owner, new ProjectQuery { Page = 0, PageSize = 0 }, CancellationToken.None);

        Assert.Equal(1, page.Page);
        Assert.Equal(12, page.PageSize);
        Assert.Single(page.Items);
    }
}
