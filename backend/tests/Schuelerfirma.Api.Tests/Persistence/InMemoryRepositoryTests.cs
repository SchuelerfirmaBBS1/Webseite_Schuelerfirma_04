using Schuelerfirma.Api.Domain;
using Schuelerfirma.Api.Infrastructure.InMemory;

namespace Schuelerfirma.Api.Tests.Persistence;

/// <summary>Runs the repository contract tests against the in-memory implementation.</summary>
internal static class InMemoryRepositories
{
    public static Repositories Create()
    {
        var store = new InMemoryStore();
        return new Repositories(
            new InMemoryUserRepository(store),
            new InMemoryRoleRepository(store),
            new InMemoryUserSessionRepository(store),
            new InMemoryCategoryRepository(store),
            new InMemoryProductRepository(store),
            new InMemoryImageRepository(store),
            new InMemoryProductImageRepository(store),
            new InMemoryEventRepository(store),
            new InMemoryEventImageRepository(store),
            new InMemoryContactRequestRepository(store),
            new InMemoryContactRequestEmailRepository(store),
            new InMemoryApplicationSettingsRepository(store));
    }
}

public class InMemoryRoleRepositoryTests : RoleRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryUserRepositoryTests : UserRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryUserSessionRepositoryTests : UserSessionRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryCategoryRepositoryTests : CategoryRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryProductRepositoryTests : ProductRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryProductImageRepositoryTests : ProductImageRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryEventRepositoryTests : EventRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryContactRequestRepositoryTests : ContactRequestRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryEventImageRepositoryTests : EventImageRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryContactRequestEmailRepositoryTests : ContactRequestEmailRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}

public class InMemoryApplicationSettingsRepositoryTests : ApplicationSettingsRepositoryContractTests
{
    protected override Repositories CreateRepositories() => InMemoryRepositories.Create();
}
