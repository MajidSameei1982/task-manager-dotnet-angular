using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TaskManager.Application.Auth;
using TaskManager.Application.Projects;
using TaskManager.Application.Tasks;
using TaskManager.Infrastructure.Auth;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Persistence.Repositories;

namespace TaskManager.Tests;

public sealed class TestServices : IDisposable
{
    private readonly SqliteConnection _connection;

    public TestServices()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        Db = new AppDbContext(options);
        Db.Database.EnsureCreated();

        var users = new UserRepository(Db);
        var projects = new ProjectRepository(Db);
        var tasks = new TaskRepository(Db);
        var tokens = new JwtTokenGenerator(Options.Create(new JwtOptions
        {
            Issuer = "Meridian",
            Audience = "Meridian",
            Key = "test-signing-key-meridian-0123456789",
            ExpiresMinutes = 60
        }));

        Auth = new AuthService(users, new PasswordHasher(), tokens);
        Projects = new ProjectService(projects);
        Tasks = new TaskService(tasks, projects);
    }

    public AppDbContext Db { get; }

    public AuthService Auth { get; }

    public ProjectService Projects { get; }

    public TaskService Tasks { get; }

    public async Task<Guid> RegisterAsync(string email, string name = "Owner")
    {
        var response = await Auth.RegisterAsync(new RegisterRequest(email, "Password1", name), CancellationToken.None);
        return response.User.Id;
    }

    public void Dispose()
    {
        Db.Dispose();
        _connection.Dispose();
    }
}
