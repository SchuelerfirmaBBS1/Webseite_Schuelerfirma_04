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

    private ProductImageService ServiceFailingWith(Exception failure)
    {
        var options = Options.Create(new ImageUploadOptions());
        return new ProductImageService(
            new InMemoryProductRepository(store),
            new FailingProductImageRepository(new InMemoryProductImageRepository(store), failure),
            new InMemoryImageRepository(store),
            new SkiaImageProcessor(options),
            options,
            NullLogger<ProductImageService>.Instance);
    }

    private static ImageUpload[] OneJpeg() => [new("foto.jpg", TestImages.Jpeg())];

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

    /// <summary>Image repository whose <see cref="AddAsync"/> fails; everything else goes to the real one.</summary>
    private sealed class FailingProductImageRepository(IProductImageRepository inner, Exception failure) : IProductImageRepository
    {
        public Task AddAsync(ProductImage assignment, Image image, byte[] data, CancellationToken cancellationToken = default) =>
            Task.FromException(failure);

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
