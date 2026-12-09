using Microsoft.EntityFrameworkCore;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// Locks the row of an event until the current transaction ends (<c>SELECT … FOR UPDATE</c>), for the same reasons
/// as <see cref="ProductRowLock"/>: uploads to the same event run one after the other (different positions, one main
/// image), and an upload cannot slip in between deleting the images of an event and deleting the event.
/// </summary>
internal static class EventRowLock
{
    /// <summary>Locks the event; must run inside a transaction.</summary>
    /// <returns><c>false</c> if the event does not exist.</returns>
    public static async Task<bool> TryLockAsync(SchuelerfirmaDbContext db, int eventId, CancellationToken cancellationToken)
    {
        // Not composed with LINQ: EF would wrap the statement in a subquery.
        var locked = await db.Database
            .SqlQuery<int>($"SELECT `EventId` AS `Value` FROM `Events` WHERE `EventId` = {eventId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return locked.Count > 0;
    }
}
