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

    private static async Task<ContactRequest> AddAtAsync(
        Repositories repos, DateTime createdAt, ContactRequestStatus status = ContactRequestStatus.New)
    {
        var request = new ContactRequest
        {
            FirstName = "Erika",
            LastName = "Mustermann",
            Email = "besucher@example.test",
            Subject = "Frage",
            Message = "Text",
            CreatedAt = createdAt,
            Status = status,
        };
        await repos.ContactRequests.AddAsync(request, createdAt);
        return request;
    }

    [Fact]
    public async Task List_ReturnsTheNewestFirst_AndTheIdDecidesBetweenEqualTimes()
    {
        var repos = CreateRepositories();
        var old = await AddAtAsync(repos, Now.AddDays(-2));
        var sameTimeFirst = await AddAtAsync(repos, Now);
        var newest = await AddAtAsync(repos, Now.AddMinutes(1));
        var sameTimeSecond = await AddAtAsync(repos, Now);

        var page = await repos.ContactRequests.ListAsync(null, 0, 10);

        Assert.Equal(4, page.TotalCount);
        Assert.Equal(
            [newest.ContactRequestId, sameTimeSecond.ContactRequestId, sameTimeFirst.ContactRequestId, old.ContactRequestId],
            page.Items.Select(r => r.ContactRequestId));
        var loaded = page.Items[0];
        Assert.Equal(("Erika", "besucher@example.test", "Text"), (loaded.FirstName, loaded.Email, loaded.Message));
        Assert.Equal(DateTimeKind.Utc, loaded.CreatedAt.Kind);
    }

    [Fact]
    public async Task List_SplitsIntoPages_WithTheTotalOnEveryPage()
    {
        var repos = CreateRepositories();
        var ids = new List<int>();
        for (var i = 0; i < 5; i++)
        {
            ids.Add((await AddAtAsync(repos, Now.AddMinutes(i))).ContactRequestId);
        }

        ids.Reverse();
        var first = await repos.ContactRequests.ListAsync(null, 0, 2);
        var second = await repos.ContactRequests.ListAsync(null, 2, 2);
        var last = await repos.ContactRequests.ListAsync(null, 4, 2);
        var beyond = await repos.ContactRequests.ListAsync(null, 10, 2);

        Assert.Equal(ids[..2], first.Items.Select(r => r.ContactRequestId));
        Assert.Equal(ids[2..4], second.Items.Select(r => r.ContactRequestId));
        Assert.Equal(ids[4..], last.Items.Select(r => r.ContactRequestId));
        Assert.Empty(beyond.Items);
        Assert.All(new[] { first, second, last, beyond }, page => Assert.Equal(5, page.TotalCount));
    }

    [Fact]
    public async Task List_FiltersByStatus_AndCountsOnlyMatchingRequests()
    {
        var repos = CreateRepositories();
        await AddAtAsync(repos, Now, ContactRequestStatus.New);
        var inProgress = await AddAtAsync(repos, Now.AddMinutes(1), ContactRequestStatus.InProgress);
        await AddAtAsync(repos, Now.AddMinutes(2), ContactRequestStatus.Done);

        var page = await repos.ContactRequests.ListAsync(ContactRequestStatus.InProgress, 0, 10);

        Assert.Equal(1, page.TotalCount);
        Assert.Equal(inProgress.ContactRequestId, Assert.Single(page.Items).ContactRequestId);
    }

    [Fact]
    public async Task List_IsEmpty_WhenNothingIsStored()
    {
        var page = await CreateRepositories().ContactRequests.ListAsync(null, 0, 10);

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task UpdateStatus_ChangesOnlyTheStatus_OfThatRequest()
    {
        var repos = CreateRepositories();
        var request = await AddContactRequestAsync(repos);
        var other = await AddContactRequestAsync(repos);

        Assert.True(await repos.ContactRequests.UpdateStatusAsync(request.ContactRequestId, ContactRequestStatus.InProgress));

        var loaded = (await repos.ContactRequests.GetByIdAsync(request.ContactRequestId))!;
        Assert.Equal(ContactRequestStatus.InProgress, loaded.Status);
        Assert.Equal(("Erika", "Frage zum Kiosk", Now), (loaded.FirstName, loaded.Subject, loaded.CreatedAt));
        Assert.Equal(ContactRequestStatus.New, (await repos.ContactRequests.GetByIdAsync(other.ContactRequestId))!.Status);
    }

    [Fact]
    public async Task UpdateStatus_ToTheCurrentStatus_StillFindsTheRequest()
    {
        var repos = CreateRepositories();
        var request = await AddContactRequestAsync(repos);

        Assert.True(await repos.ContactRequests.UpdateStatusAsync(request.ContactRequestId, ContactRequestStatus.New));
    }

    [Fact]
    public async Task UpdateStatus_ReturnsFalse_ForAnUnknownId()
    {
        Assert.False(await CreateRepositories().ContactRequests.UpdateStatusAsync(9999, ContactRequestStatus.Done));
    }

    [Fact]
    public async Task Delete_RemovesTheRequestWithItsMail_AndNothingElse()
    {
        var repos = CreateRepositories();
        var request = await AddContactRequestAsync(repos);
        var other = await AddContactRequestAsync(repos);

        Assert.True(await repos.ContactRequests.DeleteAsync(request.ContactRequestId));

        Assert.Null(await repos.ContactRequests.GetByIdAsync(request.ContactRequestId));
        Assert.Null(await repos.ContactRequestEmails.GetAsync(request.ContactRequestId));
        Assert.NotNull(await repos.ContactRequests.GetByIdAsync(other.ContactRequestId));
        Assert.NotNull(await repos.ContactRequestEmails.GetAsync(other.ContactRequestId));
        Assert.False(await repos.ContactRequests.DeleteAsync(request.ContactRequestId));
    }

    [Fact]
    public async Task Delete_ReturnsFalse_ForAnUnknownId()
    {
        Assert.False(await CreateRepositories().ContactRequests.DeleteAsync(9999));
    }
}
