using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

public abstract class ContactRequestRepositoryContractTests : RepositoryContractTests
{
    [Fact]
    public async Task Add_StoresTheRequest_AndAPendingMailDueAtTheGivenTime()
    {
        var repos = CreateRepositories();
        var dueAt = Now.AddSeconds(5);

        var request = await AddContactRequestAsync(repos, dueAt: dueAt);
        var loaded = await repos.ContactRequests.GetByIdAsync(request.ContactRequestId);
        var mail = await repos.ContactRequestEmails.GetAsync(request.ContactRequestId);

        Assert.True(request.ContactRequestId > 0);
        Assert.NotNull(loaded);
        Assert.Equal(("Erika", "Mustermann", "besucher@example.test"), (loaded.FirstName, loaded.LastName, loaded.Email));
        Assert.Equal(("Frage zum Kiosk", "Hallo,\nhabt ihr morgen geöffnet?"), (loaded.Subject, loaded.Message));
        Assert.Equal(Now, loaded.CreatedAt);
        Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);
        Assert.Equal(ContactRequestStatus.New, loaded.Status);

        Assert.NotNull(mail);
        Assert.Equal(ContactRequestEmailStatus.Pending, mail.Status);
        Assert.Equal(0, mail.AttemptCount);
        Assert.Equal(dueAt, mail.NextAttemptAt);
        Assert.Null(mail.SentAt);
        Assert.Null(mail.FailedAt);
        Assert.Null(mail.LastError);
    }

    [Fact]
    public async Task GetById_ReturnsNull_ForAnUnknownId()
    {
        var repos = CreateRepositories();

        Assert.Null(await repos.ContactRequests.GetByIdAsync(9999));
    }

    [Fact]
    public async Task DeleteByEmail_RemovesEveryRequestOfTheAddress_IgnoringCase_WithTheirMails()
    {
        var repos = CreateRepositories();
        var first = await AddContactRequestAsync(repos, "Erika@Example.test");
        var second = await AddContactRequestAsync(repos, "erika@example.TEST");
        var other = await AddContactRequestAsync(repos, "max@example.test");

        var deleted = await repos.ContactRequests.DeleteByEmailAsync("ERIKA@example.test");

        Assert.Equal(2, deleted);
        Assert.Null(await repos.ContactRequests.GetByIdAsync(first.ContactRequestId));
        Assert.Null(await repos.ContactRequests.GetByIdAsync(second.ContactRequestId));
        Assert.Null(await repos.ContactRequestEmails.GetAsync(first.ContactRequestId));
        Assert.Null(await repos.ContactRequestEmails.GetAsync(second.ContactRequestId));
        Assert.NotNull(await repos.ContactRequests.GetByIdAsync(other.ContactRequestId));
        Assert.NotNull(await repos.ContactRequestEmails.GetAsync(other.ContactRequestId));
    }

    [Fact]
    public async Task DeleteByEmail_ReturnsZero_WhenNothingIsStored()
    {
        var repos = CreateRepositories();
        await AddContactRequestAsync(repos, "max@example.test");

        Assert.Equal(0, await repos.ContactRequests.DeleteByEmailAsync("niemand@example.test"));
    }
}
