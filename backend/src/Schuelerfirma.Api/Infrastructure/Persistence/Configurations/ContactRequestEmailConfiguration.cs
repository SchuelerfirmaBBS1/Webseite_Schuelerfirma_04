using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence.Configurations;

/// <summary>Configures the database mapping for <see cref="ContactRequestEmail"/>.</summary>
public sealed class ContactRequestEmailConfiguration : IEntityTypeConfiguration<ContactRequestEmail>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ContactRequestEmail> builder)
    {
        builder.ToTable("ContactRequestEmails");

        builder.HasKey(email => email.ContactRequestId);

        builder.Property(email => email.ContactRequestId)
            .ValueGeneratedNever();

        builder.Property(email => email.Status)
            .HasConversion<string>()
            .HasMaxLength(ContactRequestConfiguration.StatusMaxLength)
            .IsRequired();

        builder.Property(email => email.AttemptCount)
            .IsRequired();

        builder.Property(email => email.NextAttemptAt)
            .HasColumnType("datetime(6)")
            .IsRequired();

        builder.Property(email => email.SentAt)
            .HasColumnType("datetime(6)")
            .IsRequired(false);

        builder.Property(email => email.FailedAt)
            .HasColumnType("datetime(6)")
            .IsRequired(false);

        builder.Property(email => email.LastError)
            .HasMaxLength(ContactRequestEmail.LastErrorMaxLength)
            .IsRequired(false);

        // The delivery asks for "pending and due", oldest first.
        builder.HasIndex(email => new { email.Status, email.NextAttemptAt })
            .HasDatabaseName("IX_ContactRequestEmails_Status_NextAttemptAt");

        // No navigation on ContactRequest: the request does not need to know its mail. Deleting the request deletes
        // the mail state in the database.
        builder.HasOne(email => email.ContactRequest)
            .WithOne()
            .HasForeignKey<ContactRequestEmail>(email => email.ContactRequestId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
