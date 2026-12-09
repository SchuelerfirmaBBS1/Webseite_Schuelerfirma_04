using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence.Configurations;

/// <summary>Configures the database mapping for <see cref="Event"/>.</summary>
/// <remarks>
/// Dates are <c>date</c> and times <c>time(0)</c> columns with the local values from Berlin, never UTC (see
/// <see cref="Event"/>). The UTC converter of the context only applies to <see cref="DateTime"/> properties.
/// </remarks>
public sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        builder.ToTable("Events");

        builder.HasKey(e => e.EventId);

        builder.Property(e => e.EventId)
            .ValueGeneratedOnAdd();

        builder.Property(e => e.Name)
            .HasMaxLength(Event.NameMaxLength)
            .IsRequired();

        builder.Property(e => e.Description)
            .HasMaxLength(Event.DescriptionMaxLength)
            .IsRequired(false);

        builder.Property(e => e.Location)
            .HasMaxLength(Event.LocationMaxLength)
            .IsRequired();

        builder.Property(e => e.StartDate)
            .IsRequired();

        // Hours and minutes only; the API accepts nothing finer.
        builder.Property(e => e.StartTime)
            .HasPrecision(0)
            .IsRequired(false);

        builder.Property(e => e.EndDate)
            .IsRequired(false);

        builder.Property(e => e.EndTime)
            .HasPrecision(0)
            .IsRequired(false);

        // Both lists are sorted by start; the filter on the end needs no index for the few events of a school year.
        builder.HasIndex(e => new { e.StartDate, e.StartTime })
            .HasDatabaseName("IX_Events_StartDate_StartTime");
    }
}
