using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MySqlConnector;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>
/// Schema rules of the image model that only a real MySQL can show: an image belongs to at most one product, and the
/// product catalog migration can be rolled back and applied again. Runs in the MySQL collection, so no repository test
/// uses the database meanwhile.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class MySqlImageSchemaTests(MySqlContainerFixture fixture) : IAsyncLifetime
{
    private const string BeforeProductCatalog = "20261120090211_InitialCreate";

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    // Leave the database on the latest migration for the other tests, whatever happened here.
    public async Task DisposeAsync()
    {
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        await db.Database.MigrateAsync();
    }

    [Fact]
    public async Task TheProductCatalogMigration_CanBeRolledBack_AndAppliedAgain()
    {
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        var migrator = db.GetService<IMigrator>();

        await migrator.MigrateAsync(BeforeProductCatalog);
        Assert.Equal(0, await CountCatalogTablesAsync(db));

        await migrator.MigrateAsync();
        Assert.Equal(5, await CountCatalogTablesAsync(db));
    }

    private static Task<int> CountCatalogTablesAsync(DbContext db) =>
        db.Database
            .SqlQueryRaw<int>(
                "SELECT COUNT(*) AS `Value` FROM information_schema.TABLES WHERE TABLE_SCHEMA = DATABASE() " +
                "AND TABLE_NAME IN ('Categories', 'Products', 'Images', 'ImageContents', 'ProductImages')")
            .SingleAsync();

    [Fact]
    public async Task AnImage_CannotBeAssignedToTwoProducts()
    {
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO `Categories` (`CategoryId`, `Name`, `IsVisible`) VALUES (11, 'Getränke', 1);" +
            "INSERT INTO `Products` (`ProductId`, `CategoryId`, `Name`, `IsPriceVisible`, `IsActive`) VALUES (21, 11, 'Saft', 1, 1), (22, 11, 'Tee', 1, 1);" +
            "INSERT INTO `Images` (`ImageId`, `FileName`, `ContentType`, `Length`) VALUES (31, 'saft.jpg', 'image/jpeg', 3);" +
            "INSERT INTO `ProductImages` (`ImageId`, `ProductId`, `SortOrder`, `IsPrimary`) VALUES (31, 21, 0, 1);");

        var error = await Assert.ThrowsAsync<MySqlException>(() => db.Database.ExecuteSqlRawAsync(
            "INSERT INTO `ProductImages` (`ImageId`, `ProductId`, `SortOrder`, `IsPrimary`) VALUES (31, 22, 0, 1);"));

        Assert.Equal(MySqlErrorCode.DuplicateKeyEntry, error.ErrorCode);
    }
}
