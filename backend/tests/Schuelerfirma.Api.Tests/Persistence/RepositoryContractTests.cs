using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Application.Images;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>The repositories under test; they must share one underlying store.</summary>
public sealed record Repositories(
    IUserRepository Users,
    IRoleRepository Roles,
    IUserSessionRepository Sessions,
    ICategoryRepository Categories,
    IProductRepository Products,
    IImageRepository Images,
    IProductImageRepository ProductImages,
    IEventRepository Events,
    IEventImageRepository EventImages,
    IContactRequestRepository ContactRequests,
    IContactRequestEmailRepository ContactRequestEmails,
    IApplicationSettingsRepository Settings);

/// <summary>
/// Base class of all repository contract tests. Every storage implementation (in-memory now, EF Core / MySQL
/// later) derives from the three contract classes and only provides <see cref="CreateRepositories"/>, so all
/// implementations are held to exactly the same behavior.
/// </summary>
public abstract class RepositoryContractTests
{
    /// <summary>Creates repositories on top of a fresh, empty store that contains only the seed roles.</summary>
    protected abstract Repositories CreateRepositories();

    protected static readonly DateTime Now = new(2026, 11, 1, 12, 0, 0, DateTimeKind.Utc);

    protected static int AdminRoleId => DefaultRoles.CreateSeed().Single(r => r.Name == DefaultRoles.Admin).RoleId;

    protected static int UserRoleId => DefaultRoles.CreateSeed().Single(r => r.Name == DefaultRoles.User).RoleId;

    protected static User NewUser(string username = "anna", string? email = null, int? roleId = null) => new()
    {
        Username = username,
        Email = email ?? $"{username}@example.test",
        PasswordHash = "hash",
        RoleId = roleId ?? UserRoleId,
        IsActive = true,
        CreatedAt = Now,
    };

    protected static async Task<User> AddUserAsync(Repositories repos, string username = "anna", int? roleId = null)
    {
        var user = NewUser(username, roleId: roleId);
        await repos.Users.AddAsync(user);
        return user;
    }

    protected static async Task<Category> AddCategoryAsync(Repositories repos, string name = "Getränke", bool isVisible = true)
    {
        var category = new Category { Name = name, IsVisible = isVisible };
        await repos.Categories.AddAsync(category);
        return category;
    }

    protected static async Task<Product> AddProductAsync(
        Repositories repos,
        int categoryId,
        string name = "Apfelsaft",
        decimal? price = 1.50m,
        bool isPriceVisible = true,
        bool isActive = true)
    {
        var product = new Product
        {
            CategoryId = categoryId,
            Name = name,
            Description = "Naturtrüb",
            Price = price,
            IsPriceVisible = isPriceVisible,
            IsActive = isActive,
        };
        await repos.Products.AddAsync(product);
        return product;
    }

    /// <summary>Stand-in image data (the JPEG signature followed by a few bytes).</summary>
    protected static readonly byte[] ImageData = [0xFF, 0xD8, 0xFF, 0xE0, 1, 2, 3, 4];

    /// <summary>
    /// Stores a new image of <paramref name="productId"/> with <paramref name="data"/> (default <see cref="ImageData"/>)
    /// and then gives it <paramref name="sortOrder"/> and <paramref name="isPrimary"/> (setting the main image takes
    /// the flag from the others); returns the assignment with <see cref="ProductImage.Image"/> set.
    /// </summary>
    /// <remarks>
    /// <c>AddAsync</c> appends and chooses the main image itself; tests that need a given position use this helper,
    /// tests of <c>AddAsync</c> call it directly.
    /// </remarks>
    protected static async Task<ProductImage> AddImageAsync(
        Repositories repos, int productId, int sortOrder, bool isPrimary = false, byte[]? data = null)
    {
        data ??= ImageData;
        var added = (await repos.ProductImages.AddAsync(productId, [new NewImage(NewImage(sortOrder, data.Length), data)])).Single();
        added.SortOrder = sortOrder;
        added.IsPrimary = isPrimary;
        Assert.True(await repos.ProductImages.UpdateAsync(added));
        return added;
    }

    /// <summary>Stores an event (Berlin local dates and times) and returns it with its id set.</summary>
    protected static async Task<Event> AddEventAsync(
        Repositories repos,
        string startDate,
        string? startTime = null,
        string? endDate = null,
        string? endTime = null,
        string name = "Weihnachtsbasar")
    {
        var @event = new Event
        {
            Name = name,
            Description = "Selbstgemachtes aus der Schülerfirma",
            Location = "Aula",
            StartDate = DateOnly.Parse(startDate, System.Globalization.CultureInfo.InvariantCulture),
            StartTime = startTime is null ? null : TimeOnly.Parse(startTime, System.Globalization.CultureInfo.InvariantCulture),
            EndDate = endDate is null ? null : DateOnly.Parse(endDate, System.Globalization.CultureInfo.InvariantCulture),
            EndTime = endTime is null ? null : TimeOnly.Parse(endTime, System.Globalization.CultureInfo.InvariantCulture),
        };
        await repos.Events.AddAsync(@event);
        return @event;
    }

    /// <summary>
    /// Stores a new image of <paramref name="eventId"/> and then gives it <paramref name="sortOrder"/> and
    /// <paramref name="isPrimary"/>, like <see cref="AddImageAsync"/> for products.
    /// </summary>
    protected static async Task<EventImage> AddEventImageAsync(
        Repositories repos, int eventId, int sortOrder, bool isPrimary = false, byte[]? data = null)
    {
        data ??= ImageData;
        var added = (await repos.EventImages.AddAsync(eventId, [new NewImage(NewImage(sortOrder, data.Length), data)])).Single();
        added.SortOrder = sortOrder;
        added.IsPrimary = isPrimary;
        Assert.True(await repos.EventImages.UpdateAsync(added));
        return added;
    }

    /// <summary>Stores a new contact request (with its pending mail, due at <paramref name="dueAt"/> or <see cref="Now"/>).</summary>
    protected static async Task<ContactRequest> AddContactRequestAsync(
        Repositories repos, string email = "besucher@example.test", DateTime? dueAt = null)
    {
        var request = new ContactRequest
        {
            FirstName = "Erika",
            LastName = "Mustermann",
            Email = email,
            Subject = "Frage zum Kiosk",
            Message = "Hallo,\nhabt ihr morgen geöffnet?",
            CreatedAt = Now,
            Status = ContactRequestStatus.New,
        };
        await repos.ContactRequests.AddAsync(request, dueAt ?? Now);
        return request;
    }

    protected static Image NewImage(int number, long length) => new()
    {
        FileName = $"bild-{number}.jpg",
        Description = $"Bild {number}",
        ContentType = "image/jpeg",
        Length = length,
    };
}
