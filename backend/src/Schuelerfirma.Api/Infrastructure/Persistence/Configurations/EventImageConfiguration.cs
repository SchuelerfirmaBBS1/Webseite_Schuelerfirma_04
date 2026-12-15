using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence.Configurations;

/// <summary>Configures the database mapping for <see cref="EventImage"/>, the assignment of images to events.</summary>
public sealed class EventImageConfiguration : IEntityTypeConfiguration<EventImage>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<EventImage> builder)
    {
        builder.ToTable("EventImages");

        // The image is the key: an image belongs to at most one event.
        builder.HasKey(link => link.ImageId);

        builder.Property(link => link.ImageId)
            .ValueGeneratedNever();

        builder.Property(link => link.SortOrder)
            .IsRequired();

        builder.Property(link => link.IsPrimary)
            .IsRequired();

        builder.HasIndex(link => link.EventId)
            .HasDatabaseName("IX_EventImages_EventId");

        // Deleting the event only removes the assignment; EfEventRepository deletes the images first.
        builder.HasOne(link => link.Event)
            .WithMany(e => e.Images)
            .HasForeignKey(link => link.EventId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Deleting an image removes its assignment.
        builder.HasOne(link => link.Image)
            .WithOne()
            .HasForeignKey<EventImage>(link => link.ImageId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}
