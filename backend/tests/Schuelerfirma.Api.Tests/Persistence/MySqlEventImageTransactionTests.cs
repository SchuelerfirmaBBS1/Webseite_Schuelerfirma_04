using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>
/// What only a real MySQL can show about changing event images: a change runs one after the other with an upload to
/// the same event (event row lock), so the event never ends up with two main images (#94). Runs in the MySQL
/// collection, so no other test uses the database meanwhile.
/// </summary>
[Collection(MySqlCollection.Name)]
public sealed class MySqlEventImageTransactionTests(MySqlContainerFixture fixture) : IAsyncLifetime
{
    private static readonly TimeSpan Blocked = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Finishes = TimeSpan.FromSeconds(10);

    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    private static async Task<int> EventIdAsync(Repositories repos)
    {
        var @event = new Event { Name = "Weihnachtsbasar", Location = "Aula", StartDate = new DateOnly(2026, 12, 5) };
        await repos.Events.AddAsync(@event);
        return @event.EventId;
    }

    /// <summary>Stores an image of the event that is not the main image.</summary>
    private static async Task<EventImage> SecondaryImageAsync(Repositories repos, int eventId)
    {
        var data = new byte[] { 1, 2, 3 };
        var image = (await repos.EventImages.AddAsync(eventId,
            [new NewImage(new Image { FileName = "alt.jpg", ContentType = "image/jpeg", Length = data.Length }, data)]))
            .Single();
        image.IsPrimary = false;
        Assert.True(await repos.EventImages.UpdateAsync(image));
        return image;
    }

    private async Task<List<int>> MainImageIdsAsync(int eventId)
    {
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        return await db.EventImages
            .Where(e => e.EventId == eventId && e.IsPrimary)
            .Select(e => e.ImageId)
            .ToListAsync();
    }

    [Fact]
    public async Task MakingAnImageTheMainImage_WaitsForARunningUpload_SoTheEventKeepsOneMainImage()
    {
        var repos = fixture.CreateRepositories();
        var eventId = await EventIdAsync(repos);
        var existing = await SecondaryImageAsync(repos, eventId);

        // A running upload: holds the event lock and has found that the event has no main image yet.
        await using var upload = await fixture.ContextFactory.CreateDbContextAsync();
        await using var transaction = await upload.Database.BeginTransactionAsync();
        await upload.Database.ExecuteSqlAsync($"SELECT `EventId` FROM `Events` WHERE `EventId` = {eventId} FOR UPDATE");

        existing.IsPrimary = true;
        var update = repos.EventImages.UpdateAsync(existing);
        var finishedEarly = await Task.WhenAny(update, Task.Delay(Blocked)) == update;

        // The upload writes its new image as main image, as it decided under the lock. Had the change not waited, it
        // would already have committed its main image and the event would now have two.
        await upload.Database.ExecuteSqlAsync(
            $"INSERT INTO `Images` (`ImageId`, `FileName`, `ContentType`, `Length`) VALUES (77, 'neu.jpg', 'image/jpeg', 3)");
        await upload.Database.ExecuteSqlAsync($"INSERT INTO `ImageContents` (`ImageId`, `Data`) VALUES (77, 0x010203)");
        await upload.Database.ExecuteSqlAsync(
            $"INSERT INTO `EventImages` (`ImageId`, `EventId`, `SortOrder`, `IsPrimary`) VALUES (77, {eventId}, 1, 1)");
        await transaction.CommitAsync();

        Assert.False(finishedEarly, "Changing the main image must wait for the upload that holds the event lock.");
        Assert.True(await update.WaitAsync(Finishes));
        Assert.Equal([existing.ImageId], await MainImageIdsAsync(eventId));
    }

    [Fact]
    public async Task ChangingAnImage_WaitsForARunningDeleteOfTheEvent_AndThenFindsNoEvent()
    {
        var repos = fixture.CreateRepositories();
        var eventId = await EventIdAsync(repos);
        var existing = await SecondaryImageAsync(repos, eventId);

        // A running delete: holds the event lock, the event and its images are gone but not committed yet.
        await using var delete = await fixture.ContextFactory.CreateDbContextAsync();
        await using var transaction = await delete.Database.BeginTransactionAsync();
        await delete.Database.ExecuteSqlAsync($"SELECT `EventId` FROM `Events` WHERE `EventId` = {eventId} FOR UPDATE");
        await delete.Database.ExecuteSqlAsync($"DELETE FROM `Images` WHERE `ImageId` = {existing.ImageId}");
        await delete.Database.ExecuteSqlAsync($"DELETE FROM `Events` WHERE `EventId` = {eventId}");

        existing.IsPrimary = true;
        var update = repos.EventImages.UpdateAsync(existing);
        var finishedEarly = await Task.WhenAny(update, Task.Delay(Blocked)) == update;
        await transaction.CommitAsync();

        // InnoDB would also make the change wait on the deleted rows without the explicit lock; this test holds the
        // result, whichever lock does it.
        Assert.False(finishedEarly, "Changing an image must wait for the delete that holds the event lock.");
        Assert.False(await update.WaitAsync(Finishes));
        await using var db = await fixture.ContextFactory.CreateDbContextAsync();
        Assert.Equal(0, await db.Images.CountAsync());
    }
}
