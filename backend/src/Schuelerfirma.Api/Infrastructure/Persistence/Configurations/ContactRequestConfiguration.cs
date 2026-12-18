using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence.Configurations;

/// <summary>Configures the database mapping for <see cref="ContactRequest"/>.</summary>
public sealed class ContactRequestConfiguration : IEntityTypeConfiguration<ContactRequest>
{
    /// <summary>Maximum length of the stored status name.</summary>
    internal const int StatusMaxLength = 20;

    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContactRequest> builder)
    {
        builder.ToTable("ContactRequests");

        builder.HasKey(request => request.ContactRequestId);

        builder.Property(request => request.ContactRequestId)
            .ValueGeneratedOnAdd();

        builder.Property(request => request.FirstName)
            .HasMaxLength(ContactRequest.NameMaxLength)
            .IsRequired();

        builder.Property(request => request.LastName)
            .HasMaxLength(ContactRequest.NameMaxLength)
            .IsRequired();

        // Case-insensitive, so deleting all requests of an address (right to erasure) finds every spelling.
        builder.Property(request => request.Email)
            .HasMaxLength(ContactRequest.EmailMaxLength)
            .UseCollation(Collations.CaseInsensitive)
            .IsRequired();

        builder.Property(request => request.Subject)
            .HasMaxLength(ContactRequest.SubjectMaxLength)
            .IsRequired();

        builder.Property(request => request.Message)
            .HasMaxLength(ContactRequest.MessageMaxLength)
            .IsRequired();

        builder.Property(request => request.CreatedAt)
            .HasColumnType("datetime(6)")
            .IsRequired();

        builder.Property(request => request.Status)
            .HasConversion<string>()
            .HasMaxLength(StatusMaxLength)
            .IsRequired();

        builder.HasIndex(request => request.Email)
            .HasDatabaseName("IX_ContactRequests_Email");

        builder.HasIndex(request => request.CreatedAt)
            .HasDatabaseName("IX_ContactRequests_CreatedAt");
    }
}
