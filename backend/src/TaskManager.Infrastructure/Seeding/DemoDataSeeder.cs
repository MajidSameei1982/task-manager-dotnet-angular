using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Abstractions;
using TaskManager.Domain.Entities;
using TaskManager.Domain.Enums;
using TaskManager.Infrastructure.Persistence;

namespace TaskManager.Infrastructure.Seeding;

public static class DemoDataSeeder
{
    public const string DemoEmail = "demo@meridian.app";
    public const string DemoPassword = "Demo12345";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, CancellationToken cancellationToken = default)
    {
        if (await db.Users.AnyAsync(user => user.Email == DemoEmail, cancellationToken))
        {
            return;
        }

        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var user = new User
        {
            Email = DemoEmail,
            DisplayName = "Demo User",
            PasswordHash = hasher.Hash(DemoPassword),
            CreatedAt = now.AddDays(-18)
        };

        var portal = CreateProject(user, "Northwind client portal", "Responsive portal for invoices, support tickets, and customer onboarding.", now.AddDays(-18), now.AddDays(-1));
        var harbor = CreateProject(user, "Harbor API hardening", "Authentication, rate limits, and audit logging for the public API.", now.AddDays(-12), now.AddDays(-2));
        var studio = CreateProject(user, "Studio ops", "Scheduling, proposals, and follow-ups for the freelance practice.", now.AddDays(-30), now.AddDays(-3));

        var tasks = new List<TaskItem>
        {
            CreateTask(portal, "Rewrite the invoice empty state", "Show a clear next step when a customer has no invoices yet.", TaskItemStatus.InProgress, TaskPriority.High, today.AddDays(2), now.AddDays(-6)),
            CreateTask(portal, "Fix the mobile nav overlapping filters", "The filter bar sits under the drawer on narrow viewports.", TaskItemStatus.InProgress, TaskPriority.Urgent, today.AddDays(-3), now.AddDays(-9)),
            CreateTask(portal, "Add passkey sign-in to the customer portal", "Support the WebAuthn flow next to the existing password form.", TaskItemStatus.Todo, TaskPriority.Urgent, today.AddDays(4), now.AddDays(-2)),
            CreateTask(portal, "Close the accessibility audit", "Remaining items are contrast on the status pills and the date picker label.", TaskItemStatus.Done, TaskPriority.High, today.AddDays(-10), now.AddDays(-14)),
            CreateTask(harbor, "Rotate the staging JWT signing key", "The current staging key was shared in a screenshot.", TaskItemStatus.Todo, TaskPriority.High, today.AddDays(-1), now.AddDays(-4)),
            CreateTask(harbor, "Document the webhook retry policy", "Cover timeouts, the backoff schedule, and the dead-letter queue.", TaskItemStatus.Todo, TaskPriority.Medium, today.AddDays(6), now.AddDays(-3)),
            CreateTask(harbor, "Add pagination tests for the search endpoint", "Cover an empty page, the last page, and a page size of one.", TaskItemStatus.InProgress, TaskPriority.Medium, today.AddDays(1), now.AddDays(-5)),
            CreateTask(harbor, "Capture traces on the checkout path", "Add OpenTelemetry spans around payment authorization.", TaskItemStatus.Todo, TaskPriority.Low, null, now.AddDays(-7)),
            CreateTask(studio, "Send the May availability note", "Clients should know which weeks are open for new work.", TaskItemStatus.Todo, TaskPriority.Medium, today.AddDays(3), now.AddDays(-1)),
            CreateTask(studio, "Invoice template polish", "Align the totals block and the payment terms on the PDF.", TaskItemStatus.InProgress, TaskPriority.Medium, today.AddDays(5), now.AddDays(-8)),
            CreateTask(studio, "Archive last year's proposals", "Move accepted and declined proposals out of the active folder.", TaskItemStatus.Done, TaskPriority.Low, today.AddDays(-20), now.AddDays(-11)),
            CreateTask(studio, "Review dependency update pull requests", "Check the Angular and .NET bumps before merging.", TaskItemStatus.Done, TaskPriority.Low, today.AddDays(-4), now.AddDays(-4))
        };

        db.Users.Add(user);
        db.Projects.AddRange(portal, harbor, studio);
        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync(cancellationToken);
    }

    private static Project CreateProject(User owner, string name, string description, DateTime createdAt, DateTime updatedAt) =>
        new()
        {
            OwnerId = owner.Id,
            Name = name,
            Description = description,
            CreatedAt = createdAt,
            UpdatedAt = updatedAt
        };

    private static TaskItem CreateTask(
        Project project,
        string title,
        string description,
        TaskItemStatus status,
        TaskPriority priority,
        DateOnly? dueDate,
        DateTime createdAt) =>
        new()
        {
            ProjectId = project.Id,
            Title = title,
            Description = description,
            Status = status,
            Priority = priority,
            DueDate = dueDate,
            CreatedAt = createdAt,
            UpdatedAt = createdAt
        };
}
