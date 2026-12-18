using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Abstractions;

/// <summary>
/// Storage for the single row of <see cref="ApplicationSettings"/>.
/// </summary>
public interface IApplicationSettingsRepository
{
    /// <summary>Returns the settings; before the first save a fresh instance with every value unset.</summary>
    Task<ApplicationSettings> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>Saves the settings (creates the row on the first save).</summary>
    Task SaveAsync(ApplicationSettings settings, CancellationToken cancellationToken = default);
}
