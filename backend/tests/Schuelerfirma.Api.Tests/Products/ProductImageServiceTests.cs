using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.Images;
using Schuelerfirma.Api.Infrastructure.InMemory;
using Schuelerfirma.Api.Tests.Images;

namespace Schuelerfirma.Api.Tests.Products;

/// <summary>How <see cref="ProductImageService"/> handles errors of the repository while saving an upload.</summary>
public class ProductImageServiceTests
{
    private const int Actor = 7;

    private readonly InMemoryStore store = new();

    private async Task<int> ProductIdAsync()
    {
        var category = new Category { Name = "Getränke", IsVisible = true };
        await new InMemoryCategoryRepository(store).AddAsync(category);
        var product = new Product { CategoryId = category.CategoryId, Name = "Apfelsaft", IsActive = true };
        await new InMemoryProductRepository(store).AddAsync(product);
        return product.ProductId;
    }

    private ProductImageService ServiceFailingWith(Exception? failure) => Service(new RecordingProductImageRepository(
        new InMemoryProductImageRepository(store), failure));

    private ProductImageService Service(IProductImageRepository productImages)
    {
        var options = Options.Create(new ImageUploadOptions());
        return new ProductImageService(
            new InMemoryProductRepository(store),
            productImages,
            new InMemoryImageRepository(store),
            new ImageUploadPreparer(new SkiaImageProcessor(options), options),
            NullLogger<ProductImageService>.Instance);
    }

    private static ImageUpload[] OneJpeg() => [new("foto.jpg", TestImages.Jpeg())];

    [Fact]
    public async Task Upload_StoresAllFilesWithOneCall_SoTheRepositoryCanStoreThemInOneTransaction()
    {
        var productId = await ProductIdAsync();
        var recording = new RecordingProductImageRepository(new InMemoryProductImageRepository(store), failure: null);
        ImageUpload[] files = [new("eins.jpg", TestImages.Jpeg()), new("zwei.png", TestImages.Png()), new("drei.webp", TestImages.Webp())];

        var result = await Service(recording).UploadAsync(Actor, productId, files);

        Assert.Equal(CatalogError.None, result.Error);
        var call = Assert.Single(recording.Calls);
        Assert.Equal(["eins.jpg", "zwei.png", "drei.webp"], call.Select(i => i.Image.FileName));
        Assert.Equal(["image/jpeg", "image/png", "image/webp"], call.Select(i => i.Image.ContentType));
        Assert.Equal([0, 1, 2], result.Value!.Select(a => a.SortOrder));
        Assert.Equal([true, false, false], result.Value!.Select(a => a.IsPrimary));
    }

    [Fact]
    public async Task Upload_WhenTheProductIsGoneWhileSaving_IsNotFound()
    {
        var productId = await ProductIdAsync();
        var service = ServiceFailingWith(new ReferencedEntityNotFoundException(nameof(Product)));

        var result = await service.UploadAsync(Actor, productId, OneJpeg());

        Assert.Equal(CatalogError.NotFound, result.Error);
    }

    [Fact]
    public async Task Upload_DoesNotHideOtherErrorsOfTheRepository()
    {
        var productId = await ProductIdAsync();
        // EF Core throws InvalidOperationException for programming errors, too (e.g. a retrying execution strategy
        // with an own transaction); they must reach the error handler (500) instead of becoming a 404.
        var service = ServiceFailingWith(new InvalidOperationException("Bug"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.UploadAsync(Actor, productId, OneJpeg()));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(ImageInput.MaxSortOrder + 1)]
    [InlineData(int.MaxValue)]
    public async Task Update_WithAPositionOutsideTheLimits_IsInvalid(int sortOrder)
    {
        var productId = await ProductIdAsync();
        var service = ServiceFailingWith(failure: null);
        var image = (await service.UploadAsync(Actor, productId, OneJpeg())).Value!.Single();

        var result = await service.UpdateAsync(Actor, productId, image.ImageId, new ImageInput(null, sortOrder, IsPrimary: true));

        Assert.Equal(CatalogError.Invalid, result.Error);
        Assert.Equal(nameof(ImageInput.SortOrder), result.Field);
        Assert.Equal(ImageInput.InvalidSortOrderMessage, result.Message);
    }

    /// <summary>
    /// Image repository that records the calls of <see cref="AddAsync"/> and fails them with <c>failure</c> if one is
    /// given; everything else goes to the real one.
    /// </summary>
    private sealed class RecordingProductImageRepository(IProductImageRepository inner, Exception? failure) : IProductImageRepository
    {
        public List<IReadOnlyList<NewImage>> Calls { get; } = [];

        public Task<IReadOnlyList<ProductImage>> AddAsync(
            int productId, IReadOnlyList<NewImage> images, CancellationToken cancellationToken = default)
        {
            Calls.Add(images);
            return failure is null
                ? inner.AddAsync(productId, images, cancellationToken)
                : Task.FromException<IReadOnlyList<ProductImage>>(failure);
        }

        public Task<ProductImage?> GetAsync(int productId, int imageId, CancellationToken cancellationToken = default) =>
            inner.GetAsync(productId, imageId, cancellationToken);

        public Task<bool> UpdateAsync(ProductImage assignment, CancellationToken cancellationToken = default) =>
            inner.UpdateAsync(assignment, cancellationToken);

        public Task<bool> DeleteAsync(int productId, int imageId, CancellationToken cancellationToken = default) =>
            inner.DeleteAsync(productId, imageId, cancellationToken);

        public Task<bool> ContainsAsync(int productId, int imageId, bool visibleOnly, CancellationToken cancellationToken = default) =>
            inner.ContainsAsync(productId, imageId, visibleOnly, cancellationToken);
    }
}
