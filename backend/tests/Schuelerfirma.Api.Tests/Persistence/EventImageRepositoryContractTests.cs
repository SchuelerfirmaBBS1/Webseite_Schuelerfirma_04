using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>Contract of <c>IEventImageRepository</c>; the same rules as for product images.</summary>
public abstract class EventImageRepositoryContractTests : RepositoryContractTests
{
    private async Task<(Repositories Repos, Event Event)> EventAsync()
    {
        var repos = CreateRepositories();
        return (repos, await AddEventAsync(repos, "2026-12-05", "18:00"));
    }

    private static NewImage Upload(int number) => new(NewImage(number, ImageData.Length), ImageData);

    [Fact]
    public async Task Add_StoresImageDataAndAssignment_AndGetReturnsThemTogether()
    {
        var (repos, stored) = await EventAsync();

        var added = (await repos.EventImages.AddAsync(stored.EventId, [Upload(3)])).Single();
        var loaded = await repos.EventImages.GetAsync(stored.EventId, added.ImageId);
        var file = await repos.Images.GetFileAsync(added.ImageId);

        Assert.True(added.ImageId > 0);
        Assert.Equal((0, true), (loaded!.SortOrder, loaded.IsPrimary));
        Assert.Equal(("bild-3.jpg", "Bild 3", "image/jpeg"), (loaded.Image!.FileName, loaded.Image.Description, loaded.Image.ContentType));
        Assert.Equal(ImageData, file!.Data);
        Assert.True(await repos.EventImages.ContainsAsync(stored.EventId, added.ImageId));
    }

    [Fact]
    public async Task Add_SeveralImages_AppendsThemInOrder_AfterTheHighestPosition_AndKeepsAnExistingMainImage()
    {
        var (repos, stored) = await EventAsync();
        var main = await AddEventImageAsync(repos, stored.EventId, sortOrder: 0, isPrimary: true);
        await AddEventImageAsync(repos, stored.EventId, sortOrder: 5);

        var added = await repos.EventImages.AddAsync(stored.EventId, [Upload(6), Upload(7)]);

        Assert.Equal([6, 7], added.Select(a => a.SortOrder));
        Assert.All(added, a => Assert.False(a.IsPrimary));
        Assert.True((await repos.EventImages.GetAsync(stored.EventId, main.ImageId))!.IsPrimary);
    }

    [Fact]
    public async Task Add_ToAnEventWithoutMainImage_MakesOnlyTheFirstNewImageTheMainImage()
    {
        var (repos, stored) = await EventAsync();

        var added = await repos.EventImages.AddAsync(stored.EventId, [Upload(1), Upload(2), Upload(3)]);

        Assert.Equal([0, 1, 2], added.Select(a => a.SortOrder));
        Assert.Equal([true, false, false], added.Select(a => a.IsPrimary));
        Assert.Equal(added.Select(a => a.ImageId), (await repos.Events.GetByIdAsync(stored.EventId))!.Images.Select(i => i.ImageId));
    }

    [Fact]
    public async Task Add_ToUnknownEvent_Throws_AndStoresNothing()
    {
        var repos = CreateRepositories();

        var exception = await Assert.ThrowsAsync<ReferencedEntityNotFoundException>(
            () => repos.EventImages.AddAsync(9999, [Upload(1), Upload(2)]));

        Assert.Equal(nameof(Event), exception.Entity);
        Assert.Null(await repos.Images.GetFileAsync(1));
        Assert.Null(await repos.Images.GetFileAsync(2));
    }

    [Fact]
    public async Task AnImage_IsOnlyFound_TogetherWithItsOwnEvent()
    {
        var (repos, stored) = await EventAsync();
        var other = await AddEventAsync(repos, "2026-12-06", name: "Adventscafé");
        var image = await AddEventImageAsync(repos, stored.EventId, sortOrder: 0);

        Assert.Null(await repos.EventImages.GetAsync(other.EventId, image.ImageId));
        Assert.False(await repos.EventImages.ContainsAsync(other.EventId, image.ImageId));
        Assert.False(await repos.EventImages.DeleteAsync(other.EventId, image.ImageId));
        Assert.False(await repos.EventImages.UpdateAsync(new EventImage
        {
            EventId = other.EventId, ImageId = image.ImageId, Image = new Image { Description = "X" },
        }));
        Assert.Equal("Bild 0", (await repos.EventImages.GetAsync(stored.EventId, image.ImageId))!.Image!.Description);
    }

    [Fact]
    public async Task AProductImageId_IsNotAnImageOfAnEvent()
    {
        var (repos, stored) = await EventAsync();
        var category = await AddCategoryAsync(repos);
        var product = await AddProductAsync(repos, category.CategoryId);
        var productImage = await AddImageAsync(repos, product.ProductId, sortOrder: 0);

        Assert.False(await repos.EventImages.ContainsAsync(stored.EventId, productImage.ImageId));
        Assert.False(await repos.EventImages.DeleteAsync(stored.EventId, productImage.ImageId));
        Assert.NotNull(await repos.Images.GetFileAsync(productImage.ImageId));
    }

    [Fact]
    public async Task Update_ChangesDescriptionAndOrder_AndTakesTheMainImageFlagOnlyFromTheSameEvent()
    {
        var (repos, stored) = await EventAsync();
        var other = await AddEventAsync(repos, "2026-12-06", name: "Adventscafé");
        var first = await AddEventImageAsync(repos, stored.EventId, sortOrder: 0, isPrimary: true);
        var second = await AddEventImageAsync(repos, stored.EventId, sortOrder: 1);
        var otherMain = await AddEventImageAsync(repos, other.EventId, sortOrder: 0, isPrimary: true);

        var updated = await repos.EventImages.UpdateAsync(new EventImage
        {
            EventId = stored.EventId,
            ImageId = second.ImageId,
            Image = new Image { Description = null },
            SortOrder = 7,
            IsPrimary = true,
        });

        var loaded = (await repos.Events.GetByIdAsync(stored.EventId))!.Images;
        Assert.True(updated);
        Assert.Equal([first.ImageId, second.ImageId], loaded.Select(i => i.ImageId));
        Assert.Equal([false, true], loaded.Select(i => i.IsPrimary));
        Assert.Equal([0, 7], loaded.Select(i => i.SortOrder));
        Assert.Null(loaded.Last().Image!.Description);
        Assert.True((await repos.EventImages.GetAsync(other.EventId, otherMain.ImageId))!.IsPrimary);
    }

    [Fact]
    public async Task Delete_RemovesTheImageAndItsData_AndLeavesTheEventWithoutMainImage()
    {
        var (repos, stored) = await EventAsync();
        var main = await AddEventImageAsync(repos, stored.EventId, sortOrder: 0, isPrimary: true);
        var rest = await AddEventImageAsync(repos, stored.EventId, sortOrder: 1);

        var deleted = await repos.EventImages.DeleteAsync(stored.EventId, main.ImageId);

        Assert.True(deleted);
        Assert.Null(await repos.Images.GetFileAsync(main.ImageId));
        Assert.Null(await repos.EventImages.GetAsync(stored.EventId, main.ImageId));
        var loaded = (await repos.Events.GetByIdAsync(stored.EventId))!.Images.Single();
        Assert.Equal((rest.ImageId, false), (loaded.ImageId, loaded.IsPrimary));
    }
}
