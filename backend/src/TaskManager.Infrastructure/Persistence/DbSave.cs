using Microsoft.EntityFrameworkCore;
using TaskManager.Application.Common;

namespace TaskManager.Infrastructure.Persistence;

internal static class DbSave
{
    public static async Task SaveAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraint(exception))
        {
            throw new ConflictException("A record with the same unique value already exists.", exception);
        }
    }

    private static bool IsUniqueConstraint(DbUpdateException exception) =>
        exception.InnerException?.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) == true;
}
