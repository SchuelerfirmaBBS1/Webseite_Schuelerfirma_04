using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.InMemory;
using Schuelerfirma.Api.Tests.Auth;

namespace Schuelerfirma.Api.Tests.Products;

public class ProductCatalogServiceTests
{
    private const int Actor = 7;

    private readonly InMemoryStore store = new();
    private readonly InMemoryProductRepository products;
    private readonly ListLoggerProvider logs = new();
    private readonly ProductCatalogService service;

    public ProductCatalogServiceTests()
    {
        products = new InMemoryProductRepository(store);
        var loggerFactory = LoggerFactory.Create(builder => builder.AddProvider(logs));
        service = new ProductCatalogService(products, new InMemoryCategoryRepository(store), loggerFactory.CreateLogger<ProductCatalogService>());
    }

    private ProductCatalogService ServiceWith(IProductRepository productRepository) =>
        new(productRepository, new InMemoryCategoryRepository(store), NullLogger<ProductCatalogService>.Instance);

    private async Task<Category> CategoryAsync(string name = "Getränke", bool isVisible = true) =>
        (await service.CreateCategoryAsync(Actor, CategoryFields(name, isVisible))).Value!;

    private static CategoryInput CategoryFields(string name, bool isVisible = true, string? description = null) =>
        new(name, description, isVisible);

    private static ProductInput Input(int categoryId, string name = "Apfelsaft", decimal? price = 1.50m, string? description = "Naturtrüb") =>
        new(categoryId, name, description, price, IsPriceVisible: true, IsActive: true);

    // ---- products ----

    [Fact]
    public async Task CreateProduct_TrimsTheName_StoresBlankDescriptionAsNull_AndLogsTheActor()
    {
        var category = await CategoryAsync();

        var result = await service.CreateProductAsync(Actor, Input(category.CategoryId, "  Apfelsaft  ", description: "   "));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal("Apfelsaft", result.Value!.Name);
        Assert.Null(result.Value.Description);
        Assert.Equal("Getränke", result.Value.Category?.Name);
        Assert.Contains($"User {Actor} created product Apfelsaft (id {result.Value.ProductId})", logs.AllText);
    }

    [Fact]
    public async Task CreateProduct_WithUnknownCategory_IsInvalidAtTheCategoryField()
    {
        var result = await service.CreateProductAsync(Actor, Input(categoryId: 9999));

        Assert.Equal(CatalogError.Invalid, result.Error);
        Assert.Equal(nameof(ProductInput.CategoryId), result.Field);
        Assert.Empty(await products.GetAllAsync());
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("1.234")]
    [InlineData("100000000")]
    public async Task CreateProduct_WithInvalidPrice_IsInvalid(string price)
    {
        var category = await CategoryAsync();

        var result = await service.CreateProductAsync(
            Actor, Input(category.CategoryId, price: decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture)));

        Assert.Equal(CatalogError.Invalid, result.Error);
        Assert.Equal(nameof(ProductInput.Price), result.Field);
        Assert.Equal(ProductRules.InvalidPriceMessage, result.Message);
    }

    [Fact]
    public void TheInvalidPriceMessage_NamesTheLimits()
    {
        Assert.Equal(
            "Der Preis muss zwischen 0 und 99.999.999,99 liegen und darf höchstens zwei Nachkommastellen haben.",
            ProductRules.InvalidPriceMessage);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("0.5")]
    [InlineData("12.34")]
    [InlineData("99999999.99")]
    public async Task CreateProduct_WithValidPrice_Succeeds(string price)
    {
        var category = await CategoryAsync();
        var value = decimal.Parse(price, System.Globalization.CultureInfo.InvariantCulture);

        var result = await service.CreateProductAsync(Actor, Input(category.CategoryId, price: value));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal(value, result.Value!.Price);
    }

    [Fact]
    public async Task CreateProduct_WithoutPrice_Succeeds()
    {
        var category = await CategoryAsync();

        var result = await service.CreateProductAsync(Actor, Input(category.CategoryId, price: null));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Null(result.Value!.Price);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateProduct_WithBlankName_IsInvalid(string name)
    {
        var category = await CategoryAsync();

        var result = await service.CreateProductAsync(Actor, Input(category.CategoryId, name));

        Assert.Equal(CatalogError.Invalid, result.Error);
        Assert.Equal(nameof(ProductInput.Name), result.Field);
    }

    [Fact]
    public async Task CreateProduct_WithTooLongTexts_IsInvalid()
    {
        var category = await CategoryAsync();

        var longName = await service.CreateProductAsync(Actor, Input(category.CategoryId, new string('a', Product.NameMaxLength + 1)));
        var longDescription = await service.CreateProductAsync(
            Actor, Input(category.CategoryId, description: new string('a', Product.DescriptionMaxLength + 1)));

        Assert.Equal(nameof(ProductInput.Name), longName.Field);
        Assert.Equal(nameof(ProductInput.Description), longDescription.Field);
    }

    [Fact]
    public async Task UpdateProduct_ChangesTheFields_AndUnknownIsNotFound()
    {
        var drinks = await CategoryAsync();
        var snacks = await CategoryAsync("Snacks");
        var product = (await service.CreateProductAsync(Actor, Input(drinks.CategoryId))).Value!;

        var result = await service.UpdateProductAsync(
            Actor, product.ProductId, new ProductInput(snacks.CategoryId, "Apfelchips", null, 2.00m, false, false));
        var unknown = await service.UpdateProductAsync(Actor, 9999, Input(drinks.CategoryId));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal("Apfelchips", result.Value!.Name);
        Assert.Equal("Snacks", result.Value.Category?.Name);
        Assert.False(result.Value.IsActive);
        Assert.Equal(CatalogError.NotFound, unknown.Error);
    }

    [Fact]
    public async Task UpdateProduct_ToUnknownCategory_IsInvalid()
    {
        var drinks = await CategoryAsync();
        var product = (await service.CreateProductAsync(Actor, Input(drinks.CategoryId))).Value!;

        var result = await service.UpdateProductAsync(Actor, product.ProductId, Input(categoryId: 9999));

        Assert.Equal(CatalogError.Invalid, result.Error);
        Assert.Equal(drinks.CategoryId, (await products.GetByIdAsync(product.ProductId))!.CategoryId);
    }

    [Fact]
    public async Task CreateAndUpdateProduct_WhenTheCategoryIsGoneWhileSaving_AreInvalidAtTheCategoryField()
    {
        var drinks = await CategoryAsync();
        var product = (await service.CreateProductAsync(Actor, Input(drinks.CategoryId))).Value!;
        var failing = new FailingProductRepository(products) { Failure = new ReferencedEntityNotFoundException(nameof(Category)) };
        var racing = ServiceWith(failing);

        var created = await racing.CreateProductAsync(Actor, Input(drinks.CategoryId));
        var updated = await racing.UpdateProductAsync(Actor, product.ProductId, Input(drinks.CategoryId));

        Assert.Equal(nameof(ProductInput.CategoryId), created.Field);
        Assert.Equal(nameof(ProductInput.CategoryId), updated.Field);
    }

    [Fact]
    public async Task CreateAndUpdateProduct_DoNotHideOtherErrorsOfTheRepository()
    {
        var drinks = await CategoryAsync();
        var product = (await service.CreateProductAsync(Actor, Input(drinks.CategoryId))).Value!;
        // EF Core throws InvalidOperationException for programming errors, too; they must reach the error handler (500).
        var failing = new FailingProductRepository(products) { Failure = new InvalidOperationException("Bug") };
        var broken = ServiceWith(failing);

        await Assert.ThrowsAsync<InvalidOperationException>(() => broken.CreateProductAsync(Actor, Input(drinks.CategoryId)));
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => broken.UpdateProductAsync(Actor, product.ProductId, Input(drinks.CategoryId)));
    }

    [Fact]
    public async Task SetPriceVisibility_ChangesTheFlag_AndUnknownIsNotFound()
    {
        var drinks = await CategoryAsync();
        var product = (await service.CreateProductAsync(Actor, Input(drinks.CategoryId))).Value!;

        var result = await service.SetPriceVisibilityAsync(Actor, product.ProductId, false);

        Assert.Equal(CatalogError.None, result.Error);
        Assert.False((await products.GetByIdAsync(product.ProductId))!.IsPriceVisible);
        Assert.Contains($"User {Actor} hid the price of product {product.ProductId}", logs.AllText);
        Assert.Equal(CatalogError.NotFound, (await service.SetPriceVisibilityAsync(Actor, 9999, true)).Error);
    }

    [Fact]
    public async Task DeleteProduct_ReturnsTheDeletedProduct_AndUnknownIsNotFound()
    {
        var drinks = await CategoryAsync();
        var product = (await service.CreateProductAsync(Actor, Input(drinks.CategoryId))).Value!;

        var result = await service.DeleteProductAsync(Actor, product.ProductId);

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal("Apfelsaft", result.Value?.Name);
        Assert.Null(await products.GetByIdAsync(product.ProductId));
        Assert.Equal(CatalogError.NotFound, (await service.DeleteProductAsync(Actor, product.ProductId)).Error);
    }

    // ---- categories ----

    [Fact]
    public async Task CreateCategory_WithDuplicateName_IgnoringCase_IsAConflict()
    {
        await CategoryAsync("Getränke");

        var result = await service.CreateCategoryAsync(Actor, CategoryFields(" getränke "));

        Assert.Equal(CatalogError.Conflict, result.Error);
        Assert.Equal(nameof(Category.Name), result.Field);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task CreateCategory_WithBlankName_IsInvalid(string name)
    {
        var result = await service.CreateCategoryAsync(Actor, CategoryFields(name));

        Assert.Equal(CatalogError.Invalid, result.Error);
    }

    [Fact]
    public async Task CreateCategory_TrimsTheDescription()
    {
        var result = await service.CreateCategoryAsync(Actor, CategoryFields("Getränke", description: "  Kalt und warm  "));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal("Kalt und warm", result.Value!.Description);
        Assert.Equal("Kalt und warm", (await service.GetCategoryAsync(result.Value.CategoryId))!.Description);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateCategory_WithoutDescriptionText_StoresNull(string? description)
    {
        var result = await service.CreateCategoryAsync(Actor, CategoryFields("Getränke", description: description));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Null((await service.GetCategoryAsync(result.Value!.CategoryId))!.Description);
    }

    [Fact]
    public async Task CreateCategory_DescriptionOfMaximumLength_WithSpacesAtTheEdges_IsAccepted()
    {
        var text = new string('a', Category.DescriptionMaxLength);

        var result = await service.CreateCategoryAsync(Actor, CategoryFields("Getränke", description: $"  {text}  "));

        Assert.Equal(CatalogError.None, result.Error);
        Assert.Equal(text, result.Value!.Description);
    }

    [Fact]
    public async Task CreateCategory_DescriptionLongerThanTheMaximum_IsInvalidAtTheDescriptionField()
    {
        var result = await service.CreateCategoryAsync(
            Actor, CategoryFields("Getränke", description: new string('a', Category.DescriptionMaxLength + 1)));

        Assert.Equal(CatalogError.Invalid, result.Error);
        Assert.Equal(nameof(CategoryInput.Description), result.Field);
        Assert.Empty(await service.GetCategoriesAsync());
    }

    [Fact]
    public async Task UpdateCategory_ReplacesTheDescription_AndBlankRemovesIt()
    {
        var drinks = (await service.CreateCategoryAsync(Actor, CategoryFields("Getränke", description: "Alt"))).Value!;

        var changed = await service.UpdateCategoryAsync(Actor, drinks.CategoryId, CategoryFields("Getränke", description: " Neu "));
        Assert.Equal(CatalogError.None, changed.Error);
        Assert.Equal("Neu", (await service.GetCategoryAsync(drinks.CategoryId))!.Description);

        var removed = await service.UpdateCategoryAsync(Actor, drinks.CategoryId, CategoryFields("Getränke", description: "  "));
        Assert.Equal(CatalogError.None, removed.Error);
        Assert.Null((await service.GetCategoryAsync(drinks.CategoryId))!.Description);
    }

    [Fact]
    public async Task UpdateCategory_DescriptionLimit_CountsAfterTrimming()
    {
        var drinks = (await service.CreateCategoryAsync(Actor, CategoryFields("Getränke", description: "Alt"))).Value!;
        var text = new string('a', Category.DescriptionMaxLength);

        var atLimit = await service.UpdateCategoryAsync(
            Actor, drinks.CategoryId, CategoryFields("Getränke", description: $" {text} "));
        var tooLong = await service.UpdateCategoryAsync(
            Actor, drinks.CategoryId, CategoryFields("Getränke", description: text + "a"));

        Assert.Equal(CatalogError.None, atLimit.Error);
        Assert.Equal(CatalogError.Invalid, tooLong.Error);
        Assert.Equal(nameof(CategoryInput.Description), tooLong.Field);
        Assert.Equal(text, (await service.GetCategoryAsync(drinks.CategoryId))!.Description);
    }

    [Fact]
    public async Task UpdateCategory_RenamesAndHides_ConflictsWithAnotherName_AndUnknownIsNotFound()
    {
        var drinks = await CategoryAsync("Getränke");
        await CategoryAsync("Snacks");

        var renamed = await service.UpdateCategoryAsync(Actor, drinks.CategoryId, CategoryFields("Kaltgetränke", isVisible: false));
        var duplicate = await service.UpdateCategoryAsync(Actor, drinks.CategoryId, CategoryFields("SNACKS"));
        var unknown = await service.UpdateCategoryAsync(Actor, 9999, CategoryFields("X"));

        Assert.Equal(CatalogError.None, renamed.Error);
        Assert.False(renamed.Value!.IsVisible);
        Assert.Equal(CatalogError.Conflict, duplicate.Error);
        Assert.Equal(CatalogError.NotFound, unknown.Error);
    }

    [Fact]
    public async Task DeleteCategory_WithProducts_IsAConflict_EmptyOneIsDeleted()
    {
        var drinks = await CategoryAsync("Getränke");
        var empty = await CategoryAsync("Leer");
        await service.CreateProductAsync(Actor, Input(drinks.CategoryId));

        var withProducts = await service.DeleteCategoryAsync(Actor, drinks.CategoryId);
        var deleted = await service.DeleteCategoryAsync(Actor, empty.CategoryId);
        var unknown = await service.DeleteCategoryAsync(Actor, empty.CategoryId);

        Assert.Equal(CatalogError.Conflict, withProducts.Error);
        Assert.Contains("Produkte", withProducts.Message);
        Assert.Equal(CatalogError.None, deleted.Error);
        Assert.Equal(CatalogError.NotFound, unknown.Error);
    }

    /// <summary>Product repository whose writes fail with <see cref="Failure"/>; reads go to the real one.</summary>
    private sealed class FailingProductRepository(IProductRepository inner) : IProductRepository
    {
        public required Exception Failure { get; init; }

        public Task<IReadOnlyList<Product>> GetAllAsync(int? categoryId = null, CancellationToken cancellationToken = default) =>
            inner.GetAllAsync(categoryId, cancellationToken);

        public Task<Product?> GetByIdAsync(int productId, CancellationToken cancellationToken = default) =>
            inner.GetByIdAsync(productId, cancellationToken);

        public Task<IReadOnlyList<Product>> GetVisibleProductsAsync(int? categoryId = null, CancellationToken cancellationToken = default) =>
            inner.GetVisibleProductsAsync(categoryId, cancellationToken);

        public Task<Product?> GetVisibleProductByIdAsync(int productId, CancellationToken cancellationToken = default) =>
            inner.GetVisibleProductByIdAsync(productId, cancellationToken);

        public Task AddAsync(Product product, CancellationToken cancellationToken = default) => Task.FromException(Failure);

        public Task UpdateAsync(Product product, CancellationToken cancellationToken = default) => Task.FromException(Failure);

        public Task<bool> SetPriceVisibilityAsync(int productId, bool isPriceVisible, CancellationToken cancellationToken = default) =>
            Task.FromException<bool>(Failure);

        public Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken = default) => Task.FromException<bool>(Failure);
    }
}
