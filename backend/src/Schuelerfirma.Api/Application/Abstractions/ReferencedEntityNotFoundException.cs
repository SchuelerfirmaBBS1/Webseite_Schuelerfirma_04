namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>
/// Thrown by a repository when a row is saved with a reference to another row that does not exist, e.g. a product
/// whose category was deleted in the meantime. A check before saving is not enough because two requests can run at
/// the same time; the repository is the one place that can decide this reliably.
/// </summary>
/// <remarks>
/// Own type instead of <see cref="InvalidOperationException"/>: .NET and EF Core throw that one for programming errors
/// as well, and a caller catching it would turn such a bug into a harmless answer.
/// </remarks>
/// <param name="entity">Name of the missing entity, e.g. <c>Category</c>.</param>
/// <param name="innerException">The provider exception, if any.</param>
public class ReferencedEntityNotFoundException(string entity, Exception? innerException = null)
    : Exception($"The referenced {entity} does not exist.", innerException)
{
    /// <summary>Name of the missing entity, e.g. <c>Category</c>.</summary>
    public string Entity { get; } = entity;
}
