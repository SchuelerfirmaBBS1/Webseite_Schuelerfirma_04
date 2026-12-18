using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence.Configurations;

/// <summary>Configures the database mapping for <see cref="ApplicationSettings"/>.</summary>
public sealed class ApplicationSettingsConfiguration : IEntityTypeConfiguration<ApplicationSettings>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ApplicationSettings> builder)
    {
        builder.ToTable("ApplicationSettings");

        builder.HasKey(settings => settings.ApplicationSettingsId);

        // Always ApplicationSettings.SingletonId; the repository writes that one row.
        builder.Property(settings => settings.ApplicationSettingsId)
            .ValueGeneratedNever();

        builder.Property(settings => settings.ContactEmail)
            .HasMaxLength(ApplicationSettings.ContactEmailMaxLength)
            .IsRequired(false);
    }
}
