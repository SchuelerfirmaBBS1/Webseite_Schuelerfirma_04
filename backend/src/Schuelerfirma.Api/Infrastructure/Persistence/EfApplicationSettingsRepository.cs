using Microsoft.EntityFrameworkCore;
using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.Persistence;

/// <summary>
/// EF Core / MySQL implementation of <see cref="IApplicationSettingsRepository"/>. Reads and writes the row with
/// <see cref="ApplicationSettings.SingletonId"/>.
/// </summary>
public sealed class EfApplicationSettingsRepository(IDbContextFactory<SchuelerfirmaDbContext> contextFactory)
    : IApplicationSettingsRepository
{
    /// <inheritdoc />
    public async Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.ApplicationSettings
            .AsNoTracking()
            .SingleOrDefaultAsync(s => s.ApplicationSettingsId == ApplicationSettings.SingletonId, cancellationToken)
            ?? new ApplicationSettings();
    }

    /// <inheritdoc />
    public async Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        // Update first; only the very first save inserts the row. If two first saves race, the loser updates.
        for (var round = 0; round < 2; round++)
        {
            var updated = await db.ApplicationSettings
                .Where(s => s.ApplicationSettingsId == ApplicationSettings.SingletonId)
                .ExecuteUpdateAsync(setters => setters.SetProperty(s => s.ContactEmail, settings.ContactEmail), cancellationToken);
            if (updated > 0)
            {
                return;
            }

            db.ApplicationSettings.Add(new ApplicationSettings
            {
                ApplicationSettingsId = ApplicationSettings.SingletonId,
                ContactEmail = settings.ContactEmail,
            });
            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return;
            }
            catch (DbUpdateException ex) when (round == 0 && MySqlExceptionTranslator.IsDuplicateEntry(ex))
            {
                db.ChangeTracker.Clear();
            }
        }
    }
}
