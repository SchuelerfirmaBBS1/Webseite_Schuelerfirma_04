using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

public abstract class ApplicationSettingsRepositoryContractTests : RepositoryContractTests
{
    [Fact]
    public async Task Get_ReturnsUnsetSettings_BeforeTheFirstSave()
    {
        var repos = CreateRepositories();

        var settings = await repos.Settings.GetAsync();

        Assert.Equal(ApplicationSettings.SingletonId, settings.ApplicationSettingsId);
        Assert.Null(settings.ContactEmail);
    }

    [Fact]
    public async Task Save_CreatesTheRow_AndLaterSavesChangeIt()
    {
        var repos = CreateRepositories();

        await repos.Settings.SaveAsync(new ApplicationSettings { ContactEmail = "info@example.test" });
        var first = await repos.Settings.GetAsync();
        await repos.Settings.SaveAsync(new ApplicationSettings { ContactEmail = "kontakt@example.test" });
        var second = await repos.Settings.GetAsync();

        Assert.Equal("info@example.test", first.ContactEmail);
        Assert.Equal("kontakt@example.test", second.ContactEmail);
        Assert.Equal(ApplicationSettings.SingletonId, second.ApplicationSettingsId);
    }

    [Fact]
    public async Task Get_ReturnsACopy()
    {
        var repos = CreateRepositories();
        await repos.Settings.SaveAsync(new ApplicationSettings { ContactEmail = "info@example.test" });

        var settings = await repos.Settings.GetAsync();
        settings.ContactEmail = "geaendert@example.test";

        Assert.Equal("info@example.test", (await repos.Settings.GetAsync()).ContactEmail);
    }
}
