using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Infrastructure.InMemory;

/// <summary>In-memory <see cref="IApplicationSettingsRepository"/> for development and tests.</summary>
public sealed class InMemoryApplicationSettingsRepository(InMemoryStore store) : IApplicationSettingsRepository
{
    /// <inheritdoc />
    public Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken = default)
    {
        lock (store.Sync)
        {
            return Task.FromResult(store.Settings is null ? new ApplicationSettings() : InMemoryStore.Copy(store.Settings));
        }
    }

    /// <inheritdoc />
    public Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(settings);

        lock (store.Sync)
        {
            var stored = InMemoryStore.Copy(settings);
            stored.ApplicationSettingsId = ApplicationSettings.SingletonId;
            store.Settings = stored;
            return Task.CompletedTask;
        }
    }
}
