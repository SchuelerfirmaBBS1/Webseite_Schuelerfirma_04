using System.Globalization;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>
/// The shared data of the in-memory repositories. Everything is guarded by <see cref="Sync"/>, and
/// only copies leave the store, which mimics detached EF Core entities. For development and tests only.
/// </summary>
public sealed class InMemoryStore
{
    /// <summary>Lock that every repository holds while it reads or writes the store.</summary>
    internal object Sync { get; } = new();

    internal List<Role> Roles { get; } = [.. DefaultRoles.CreateSeed()];

    internal List<User> Users { get; } = [];

    internal Dictionary<string, UserSession> Sessions { get; } = [];

    internal int LastUserId { get; set; }

    internal List<Category> Categories { get; } = [];

    internal List<Product> Products { get; } = [];

    internal List<Image> Images { get; } = [];

    /// <summary>Image data by <see cref="Image.ImageId"/>; removed together with the image.</summary>
    internal Dictionary<int, ImageContent> ImageContents { get; } = [];

    /// <summary>Which image belongs to which product.</summary>
    internal List<ProductImage> ProductImages { get; } = [];

    internal List<Event> Events { get; } = [];

    /// <summary>Which image belongs to which event.</summary>
    internal List<EventImage> EventImages { get; } = [];

    internal int LastCategoryId { get; set; }

    internal int LastProductId { get; set; }

    internal int LastEventId { get; set; }

    internal int LastImageId { get; set; }

    internal List<ContactRequest> ContactRequests { get; } = [];

    /// <summary>Mail state by <see cref="ContactRequestEmail.ContactRequestId"/>; removed together with the request.</summary>
    internal Dictionary<int, ContactRequestEmail> ContactRequestEmails { get; } = [];

    internal int LastContactRequestId { get; set; }

    /// <summary>The single settings row, or <c>null</c> before the first save.</summary>
    internal ApplicationSettings? Settings { get; set; }

    internal static bool SameText(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Order of names in lists, close to the MySQL collation <c>utf8mb4_0900_as_ci</c>: Unicode rules, case-insensitive,
    /// accent-sensitive. An ordinal comparison would put „Äpfel“ after „Zitrone“, MySQL puts it before „Birne“.
    /// </summary>
    internal static StringComparer NameOrder { get; } = StringComparer.Create(CultureInfo.InvariantCulture, ignoreCase: true);

    internal static Role Copy(Role role) => new() { RoleId = role.RoleId, Name = role.Name };

    internal static User Copy(User user, Role? role = null) => new()
    {
        UserId = user.UserId,
        RoleId = user.RoleId,
        Role = role is null ? null : Copy(role),
        Username = user.Username,
        Email = user.Email,
        PasswordHash = user.PasswordHash,
        IsActive = user.IsActive,
        FailedLoginCount = user.FailedLoginCount,
        LockoutEnd = user.LockoutEnd,
        MustChangePassword = user.MustChangePassword,
        CreatedAt = user.CreatedAt,
        LastLoginAt = user.LastLoginAt,
    };

    internal static UserSession Copy(UserSession session) => new()
    {
        SessionKeyHash = session.SessionKeyHash,
        UserId = session.UserId,
        Ticket = (byte[])session.Ticket.Clone(),
        CreatedAt = session.CreatedAt,
        ExpiresAt = session.ExpiresAt,
    };

    internal static Category Copy(Category category) => new()
    {
        CategoryId = category.CategoryId,
        Name = category.Name,
        Description = category.Description,
        IsVisible = category.IsVisible,
    };

    internal static Image Copy(Image image) => new()
    {
        ImageId = image.ImageId,
        FileName = image.FileName,
        Description = image.Description,
        ContentType = image.ContentType,
        Length = image.Length,
    };

    internal static ContactRequest Copy(ContactRequest request) => new()
    {
        ContactRequestId = request.ContactRequestId,
        FirstName = request.FirstName,
        LastName = request.LastName,
        Email = request.Email,
        Subject = request.Subject,
        Message = request.Message,
        CreatedAt = request.CreatedAt,
        Status = request.Status,
    };

    /// <summary>Copy of a mail state, optionally with its request.</summary>
    internal static ContactRequestEmail Copy(ContactRequestEmail email, ContactRequest? request = null) => new()
    {
        ContactRequestId = email.ContactRequestId,
        ContactRequest = request is null ? null : Copy(request),
        Status = email.Status,
        AttemptCount = email.AttemptCount,
        NextAttemptAt = email.NextAttemptAt,
        SentAt = email.SentAt,
        FailedAt = email.FailedAt,
        LastError = email.LastError,
    };

    internal static ApplicationSettings Copy(ApplicationSettings settings) => new()
    {
        ApplicationSettingsId = settings.ApplicationSettingsId,
        ContactEmail = settings.ContactEmail,
    };

    /// <summary>Copy of an assignment without navigations.</summary>
    internal static ProductImage Copy(ProductImage assignment) => new()
    {
        ImageId = assignment.ImageId,
        ProductId = assignment.ProductId,
        SortOrder = assignment.SortOrder,
        IsPrimary = assignment.IsPrimary,
    };

    /// <summary>Copy of a stored assignment with its image record loaded.</summary>
    internal ProductImage Materialize(ProductImage stored)
    {
        var copy = Copy(stored);
        copy.Image = Copy(Images.Single(i => i.ImageId == stored.ImageId));
        return copy;
    }

    /// <summary>Copy of an assignment without navigations.</summary>
    internal static EventImage Copy(EventImage assignment) => new()
    {
        ImageId = assignment.ImageId,
        EventId = assignment.EventId,
        SortOrder = assignment.SortOrder,
        IsPrimary = assignment.IsPrimary,
    };

    /// <summary>Copy of a stored assignment with its image record loaded.</summary>
    internal EventImage Materialize(EventImage stored)
    {
        var copy = Copy(stored);
        copy.Image = Copy(Images.Single(i => i.ImageId == stored.ImageId));
        return copy;
    }

    /// <summary>Copy of a stored event with its images (ordered) loaded.</summary>
    internal Event Materialize(Event stored) => new()
    {
        EventId = stored.EventId,
        Name = stored.Name,
        Description = stored.Description,
        Location = stored.Location,
        StartDate = stored.StartDate,
        StartTime = stored.StartTime,
        EndDate = stored.EndDate,
        EndTime = stored.EndTime,
        Images =
        [
            .. EventImages
                .Where(e => e.EventId == stored.EventId)
                .OrderBy(e => e.SortOrder)
                .ThenBy(e => e.ImageId)
                .Select(Materialize),
        ],
    };

    /// <summary>Removes an image with its data and every assignment to it.</summary>
    internal void RemoveImage(int imageId)
    {
        Images.RemoveAll(i => i.ImageId == imageId);
        ImageContents.Remove(imageId);
        ProductImages.RemoveAll(p => p.ImageId == imageId);
        EventImages.RemoveAll(e => e.ImageId == imageId);
    }

    /// <summary>Copy of a stored user with its role loaded.</summary>
    internal User Materialize(User stored) => Copy(stored, Roles.Single(r => r.RoleId == stored.RoleId));

    /// <summary>Copy of a stored product with its category and its images (ordered) loaded.</summary>
    internal Product Materialize(Product stored) => new()
    {
        ProductId = stored.ProductId,
        CategoryId = stored.CategoryId,
        Category = Copy(Categories.Single(c => c.CategoryId == stored.CategoryId)),
        Name = stored.Name,
        Description = stored.Description,
        Price = stored.Price,
        IsPriceVisible = stored.IsPriceVisible,
        IsActive = stored.IsActive,
        Images =
        [
            .. ProductImages
                .Where(p => p.ProductId == stored.ProductId)
                .OrderBy(p => p.SortOrder)
                .ThenBy(p => p.ImageId)
                .Select(Materialize),
        ],
    };
}
