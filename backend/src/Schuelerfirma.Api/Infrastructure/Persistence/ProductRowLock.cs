using Microsoft.EntityFrameworkCore;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// Locks the row of a product until the current transaction ends (<c>SELECT … FOR UPDATE</c>). Everything that adds
/// images to a product or deletes it takes this lock first, so these operations run one after the other for the same
/// product: two uploads get different positions and only one main image (without the lock both would read the
/// positions before the other commits), and an upload cannot slip in between deleting the images of a product and
/// deleting the product, which would leave image data without owner.
/// </summary>
/// <remarks>
/// For the delete, InnoDB's own locks already prevent that in the default isolation level (REPEATABLE READ); the
/// explicit lock makes it independent of the isolation level and of how EF Core translates the delete.
/// <c>MySqlProductImageTransactionTests</c> shows both cases.
/// </remarks>
internal static class ProductRowLock
{
    /// <summary>Locks the product; must run inside a transaction.</summary>
    /// <returns><c>false</c> if the product does not exist.</returns>
    public static async Task<bool> TryLockAsync(SchuelerfirmaDbContext db, int productId, CancellationToken cancellationToken)
    {
        // Not composed with LINQ: EF would wrap the statement in a subquery.
        var locked = await db.Database
            .SqlQuery<int>($"SELECT `ProductId` AS `Value` FROM `Products` WHERE `ProductId` = {productId} FOR UPDATE")
            .ToListAsync(cancellationToken);
        return locked.Count > 0;
    }
}
