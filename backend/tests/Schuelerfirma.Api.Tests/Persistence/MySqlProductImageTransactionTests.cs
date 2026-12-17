using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>
/// What only a real MySQL can show about storing product images: an upload is stored completely or not at all, and
/// uploading to a product, deleting it and changing its images run one after the other (product row lock), so no
/// image data is left without owner and the product never has two main images (#88). Runs in the MySQL collection,
/// so no other test uses the database meanwhile.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class MySqlProductImageTransactionTests(MySqlContainerFixture fixture) : IAsyncLifetime
{
    private static readonly TimeSpan Blocked = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Finishes = TimeSpan.FromSeconds(10);

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<int> ProductIdAsync(Repositories repos)
    {
        var category = new Category { Name = "Getränke", IsVisible = true };
        await repos.Categories.AddAsync(category);
        var product = new Product { CategoryId = category.CategoryId, Name = "Apfelsaft", IsActive = true };
        await repos.Products.AddAsync(product);
        return product.ProductId;
    }

    private static NewImage Upload(string fileName, byte[] data) =>
        new(new Image { FileName = fileName, ContentType = "image/jpeg", Length = data.Length }, data);

    private async Task<(int Images, int Contents, int Assignments)> CountRowsAsync()
    {
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        return (await db.Images.CountAsync(), await db.ImageContents.CountAsync(), await db.ProductImages.CountAsync());
    }

    [Fact]
    public async Task Add_WhenOneImageCannotBeStored_StoresNoneOfTheImages()
    {
        var repos = fixture.CreateRepositories();
        var productId = await ProductIdAsync(repos);
        // One byte more than MEDIUMBLOB holds: MySQL (strict mode) rejects the second image after the first is written.
        var tooLarge = new byte[ImageContent.DataMaxLength + 1];

        await Assert.ThrowsAsync<DbUpdateException>(() => repos.ProductImages.AddAsync(
            productId, [Upload("passt.jpg", [1, 2, 3]), Upload("zu-gross.jpg", tooLarge)]));

        Assert.Equal((0, 0, 0), await CountRowsAsync());
    }

    [Fact]
    public async Task AnUpload_WaitsForARunningUploadToTheSameProduct_AndAppendsAfterItsImages()
    {
        var repos = fixture.CreateRepositories();
        var productId = await ProductIdAsync(repos);

        // A running upload: holds the product lock and has written its main image at position 0, not committed yet.
        await using var first = await fixture.ContextFactory.CreateDbContextAsync();
        await using var transaction = await first.Database.BeginTransactionAsync();
        await first.Database.ExecuteSqlAsync($"SELECT `ProductId` FROM `Products` WHERE `ProductId` = {productId} FOR UPDATE");
        await first.Database.ExecuteSqlAsync(
            $"INSERT INTO `Images` (`ImageId`, `FileName`, `ContentType`, `Length`) VALUES (77, 'erstes.jpg', 'image/jpeg', 3)");
        await first.Database.ExecuteSqlAsync($"INSERT INTO `ImageContents` (`ImageId`, `Data`) VALUES (77, 0x010203)");
        await first.Database.ExecuteSqlAsync(
            $"INSERT INTO `ProductImages` (`ImageId`, `ProductId`, `SortOrder`, `IsPrimary`) VALUES (77, {productId}, 0, 1)");

        // Without the lock, the second upload would read the positions before the first one commits and also take
        // position 0 and the main image.
        var second = repos.ProductImages.AddAsync(productId, [Upload("zweites.jpg", [4, 5, 6])]);
        var finishedEarly = await Task.WhenAny(second, Task.Delay(Blocked)) == second;
        await transaction.CommitAsync();

        Assert.False(finishedEarly, "The second upload must wait for the first one, which holds the product lock.");
        var added = (await second.WaitAsync(Finishes)).Single();
        Assert.Equal((1, false), (added.SortOrder, added.IsPrimary));
    }

    [Fact]
    public async Task DeletingTheProduct_WaitsForARunningUpload_AndDeletesItsImagesToo()
    {
        var repos = fixture.CreateRepositories();
        var productId = await ProductIdAsync(repos);

        // A running upload: holds the product lock and has written its rows, but not committed yet.
        await using var upload = await fixture.ContextFactory.CreateDbContextAsync();
        await using var transaction = await upload.Database.BeginTransactionAsync();
        await upload.Database.ExecuteSqlAsync($"SELECT `ProductId` FROM `Products` WHERE `ProductId` = {productId} FOR UPDATE");
        await upload.Database.ExecuteSqlAsync(
            $"INSERT INTO `Images` (`ImageId`, `FileName`, `ContentType`, `Length`) VALUES (77, 'neu.jpg', 'image/jpeg', 3)");
        await upload.Database.ExecuteSqlAsync($"INSERT INTO `ImageContents` (`ImageId`, `Data`) VALUES (77, 0x010203)");
        await upload.Database.ExecuteSqlAsync(
            $"INSERT INTO `ProductImages` (`ImageId`, `ProductId`, `SortOrder`, `IsPrimary`) VALUES (77, {productId}, 0, 1)");

        // InnoDB would also make the delete wait without the explicit lock (REPEATABLE READ); this test holds the
        // result, whichever lock does it.
        var delete = repos.Products.DeleteAsync(productId);
        var finishedEarly = await Task.WhenAny(delete, Task.Delay(Blocked)) == delete;
        await transaction.CommitAsync();

        Assert.False(finishedEarly, "Deleting the product must wait for the upload that holds the product lock.");
        Assert.True(await delete.WaitAsync(Finishes));
        Assert.Equal((0, 0, 0), await CountRowsAsync());
    }

    [Fact]
    public async Task AnUpload_WaitsForARunningDelete_AndThenFindsNoProduct()
    {
        var repos = fixture.CreateRepositories();
        var productId = await ProductIdAsync(repos);

        // A running delete: holds the product lock, the product is gone but not committed yet.
        await using var delete = await fixture.ContextFactory.CreateDbContextAsync();
        await using var transaction = await delete.Database.BeginTransactionAsync();
        await delete.Database.ExecuteSqlAsync($"SELECT `ProductId` FROM `Products` WHERE `ProductId` = {productId} FOR UPDATE");
        await delete.Database.ExecuteSqlAsync($"DELETE FROM `Products` WHERE `ProductId` = {productId}");

        var upload = repos.ProductImages.AddAsync(productId, [Upload("neu.jpg", [1, 2, 3])]);
        var finishedEarly = await Task.WhenAny(upload, Task.Delay(Blocked)) == upload;
        await transaction.CommitAsync();

        Assert.False(finishedEarly, "The upload must wait for the delete that holds the product lock.");
        var exception = await Assert.ThrowsAsync<ReferencedEntityNotFoundException>(() => upload.WaitAsync(Finishes));
        Assert.Equal(nameof(Product), exception.Entity);
        Assert.Equal((0, 0, 0), await CountRowsAsync());
    }

    [Fact]
    public async Task MakingAnImageTheMainImage_WaitsForARunningUpload_SoTheProductKeepsOneMainImage()
    {
        var repos = fixture.CreateRepositories();
        var productId = await ProductIdAsync(repos);
        // An image that is not the main image.
        var existing = (await repos.ProductImages.AddAsync(productId, [Upload("alt.jpg", [1, 2, 3])])).Single();
        existing.IsPrimary = false;
        Assert.True(await repos.ProductImages.UpdateAsync(existing));

        // A running upload: holds the product lock and has found that the product has no main image yet.
        await using var upload = await fixture.ContextFactory.CreateDbContextAsync();
        await using var transaction = await upload.Database.BeginTransactionAsync();
        await upload.Database.ExecuteSqlAsync($"SELECT `ProductId` FROM `Products` WHERE `ProductId` = {productId} FOR UPDATE");

        existing.IsPrimary = true;
        var update = repos.ProductImages.UpdateAsync(existing);
        var finishedEarly = await Task.WhenAny(update, Task.Delay(Blocked)) == update;

        // The upload writes its new image as main image, as it decided under the lock. Had the change not waited, it
        // would already have committed its main image and the product would now have two.
        await upload.Database.ExecuteSqlAsync(
            $"INSERT INTO `Images` (`ImageId`, `FileName`, `ContentType`, `Length`) VALUES (77, 'neu.jpg', 'image/jpeg', 3)");
        await upload.Database.ExecuteSqlAsync($"INSERT INTO `ImageContents` (`ImageId`, `Data`) VALUES (77, 0x010203)");
        await upload.Database.ExecuteSqlAsync(
            $"INSERT INTO `ProductImages` (`ImageId`, `ProductId`, `SortOrder`, `IsPrimary`) VALUES (77, {productId}, 1, 1)");
        await transaction.CommitAsync();

        Assert.False(finishedEarly, "Changing the main image must wait for the upload that holds the product lock.");
        Assert.True(await update.WaitAsync(Finishes));
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        var mainImageIds = await db.ProductImages
            .Where(p => p.ProductId == productId && p.IsPrimary)
            .Select(p => p.ImageId)
            .ToListAsync();
        Assert.Equal([existing.ImageId], mainImageIds);
    }
}
