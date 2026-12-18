using Schuelerfirma.Api.Application.Abstractions;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests.Persistence;

public abstract class ContactRequestEmailRepositoryContractTests : RepositoryContractTests
{
    [Fact]
    public async Task GetDue_ReturnsOnlyPendingMailsThatAreDue_OldestFirst_WithTheirRequest()
    {
        var repos = CreateRepositories();
        var later = await AddContactRequestAsync(repos, "b@example.test", dueAt: Now.AddMinutes(-1));
        var earlier = await AddContactRequestAsync(repos, "a@example.test", dueAt: Now.AddMinutes(-5));
        await AddContactRequestAsync(repos, "c@example.test", dueAt: Now.AddMinutes(1));
        var sent = await AddContactRequestAsync(repos, "d@example.test", dueAt: Now.AddMinutes(-10));
        await repos.ContactRequestEmails.MarkSentAsync(sent.ContactRequestId, Now);

        var due = await repos.ContactRequestEmails.GetDueAsync(Now, maxCount: 10);

        Assert.Equal([earlier.ContactRequestId, later.ContactRequestId], due.Select(e => e.ContactRequestId));
        Assert.Equal("a@example.test", due[0].ContactRequest?.Email);
        Assert.Equal("Hallo,\nhabt ihr morgen geöffnet?", due[0].ContactRequest?.Message);
    }

    [Fact]
    public async Task GetDue_ReturnsAtMostMaxCount()
    {
        var repos = CreateRepositories();
        for (var i = 0; i < 3; i++)
        {
            await AddContactRequestAsync(repos, $"{i}@example.test", dueAt: Now.AddMinutes(-i));
        }

        Assert.Equal(2, (await repos.ContactRequestEmails.GetDueAsync(Now, maxCount: 2)).Count);
    }

    [Fact]
    public async Task MarkSent_SetsTheState_AndOnlyAppliesToPendingMails()
    {
        var repos = CreateRepositories();
        var request = await AddContactRequestAsync(repos);
        var id = request.ContactRequestId;
        await repos.ContactRequestEmails.RescheduleAsync(id, 1, Now, "Fehler");

        Assert.True(await repos.ContactRequestEmails.MarkSentAsync(id, Now.AddMinutes(1)));
        Assert.False(await repos.ContactRequestEmails.MarkSentAsync(id, Now.AddMinutes(2)));
        Assert.False(await repos.ContactRequestEmails.MarkSentAsync(9999, Now));

        var mail = await repos.ContactRequestEmails.GetAsync(id);
        Assert.Equal(ContactRequestEmailStatus.Sent, mail!.Status);
        Assert.Equal(Now.AddMinutes(1), mail.SentAt);
        Assert.Null(mail.LastError);
    }

    [Fact]
    public async Task Reschedule_KeepsTheMailPending_WithAttemptsNextAttemptAndError()
    {
        var repos = CreateRepositories();
        var id = (await AddContactRequestAsync(repos)).ContactRequestId;

        Assert.True(await repos.ContactRequestEmails.RescheduleAsync(id, 2, Now.AddMinutes(4), "SocketException: refused"));

        var mail = await repos.ContactRequestEmails.GetAsync(id);
        Assert.Equal(ContactRequestEmailStatus.Pending, mail!.Status);
        Assert.Equal(2, mail.AttemptCount);
        Assert.Equal(Now.AddMinutes(4), mail.NextAttemptAt);
        Assert.Equal("SocketException: refused", mail.LastError);
        Assert.Empty(await repos.ContactRequestEmails.GetDueAsync(Now, 10));
    }

    [Fact]
    public async Task MarkFailed_KeepsTheMail_AsFailedWithItsError()
    {
        var repos = CreateRepositories();
        var id = (await AddContactRequestAsync(repos)).ContactRequestId;

        Assert.True(await repos.ContactRequestEmails.MarkFailedAsync(id, 6, Now.AddHours(1), "AuthenticationException: denied"));
        Assert.False(await repos.ContactRequestEmails.MarkFailedAsync(id, 7, Now.AddHours(2), "again"));

        var mail = await repos.ContactRequestEmails.GetAsync(id);
        Assert.Equal(ContactRequestEmailStatus.Failed, mail!.Status);
        Assert.Equal(6, mail.AttemptCount);
        Assert.Equal(Now.AddHours(1), mail.FailedAt);
        Assert.Equal("AuthenticationException: denied", mail.LastError);
        Assert.Empty(await repos.ContactRequestEmails.GetDueAsync(Now.AddDays(1), 10));
    }

    [Fact]
    public async Task List_FiltersByStatus_OrderedById()
    {
        var repos = CreateRepositories();
        var pending = await AddContactRequestAsync(repos, "a@example.test");
        var failed = await AddContactRequestAsync(repos, "b@example.test");
        var sent = await AddContactRequestAsync(repos, "c@example.test");
        await repos.ContactRequestEmails.MarkFailedAsync(failed.ContactRequestId, 1, Now, "Fehler");
        await repos.ContactRequestEmails.MarkSentAsync(sent.ContactRequestId, Now);

        var all = await repos.ContactRequestEmails.ListAsync();
        var onlyFailed = await repos.ContactRequestEmails.ListAsync(ContactRequestEmailStatus.Failed);

        Assert.Equal([pending.ContactRequestId, failed.ContactRequestId, sent.ContactRequestId], all.Select(e => e.ContactRequestId));
        Assert.Null(all[0].ContactRequest);
        Assert.Equal([failed.ContactRequestId], onlyFailed.Select(e => e.ContactRequestId));
    }

    [Theory]
    [InlineData(ContactRequestEmailStatus.Sent)]
    [InlineData(ContactRequestEmailStatus.Failed)]
    public async Task Requeue_MakesASentOrFailedMailPendingAndDueAgain_WithoutAttemptsAndError(ContactRequestEmailStatus before)
    {
        var repos = CreateRepositories();
        var id = (await AddContactRequestAsync(repos)).ContactRequestId;
        if (before == ContactRequestEmailStatus.Sent)
        {
            await repos.ContactRequestEmails.MarkSentAsync(id, Now);
        }
        else
        {
            await repos.ContactRequestEmails.MarkFailedAsync(id, 6, Now, "Fehler");
        }

        var result = await repos.ContactRequestEmails.RequeueAsync(id, Now.AddHours(1));

        var mail = await repos.ContactRequestEmails.GetAsync(id);
        Assert.Equal(RequeueResult.Requeued, result);
        Assert.Equal(ContactRequestEmailStatus.Pending, mail!.Status);
        Assert.Equal(0, mail.AttemptCount);
        Assert.Equal(Now.AddHours(1), mail.NextAttemptAt);
        Assert.Null(mail.SentAt);
        Assert.Null(mail.FailedAt);
        Assert.Null(mail.LastError);
    }

    [Fact]
    public async Task Requeue_ReportsDuePendingMailsAndUnknownRequests_WithoutChanges()
    {
        var repos = CreateRepositories();
        var id = (await AddContactRequestAsync(repos)).ContactRequestId;
        await repos.ContactRequestEmails.RescheduleAsync(id, 2, Now, "Fehler"); // due now: the delivery may be sending it

        Assert.Equal(RequeueResult.AlreadyPending, await repos.ContactRequestEmails.RequeueAsync(id, Now));
        Assert.Equal(RequeueResult.NotFound, await repos.ContactRequestEmails.RequeueAsync(9999, Now));
        Assert.Equal(2, (await repos.ContactRequestEmails.GetAsync(id))!.AttemptCount);
        Assert.Null(await repos.ContactRequestEmails.GetAsync(9999));
    }

    [Fact]
    public async Task Requeue_MakesAMailWaitingForItsNextAttemptDueNow()
    {
        var repos = CreateRepositories();
        var id = (await AddContactRequestAsync(repos)).ContactRequestId;
        await repos.ContactRequestEmails.RescheduleAsync(id, 2, Now.AddMinutes(16), "Fehler");

        Assert.Equal(RequeueResult.Requeued, await repos.ContactRequestEmails.RequeueAsync(id, Now));

        var mail = (await repos.ContactRequestEmails.GetAsync(id))!;
        Assert.Equal((ContactRequestEmailStatus.Pending, 0, Now, (string?)null), (mail.Status, mail.AttemptCount, mail.NextAttemptAt, mail.LastError));
    }

    [Fact]
    public async Task RequeueFailed_AlsoMakesWaitingMailsDueNow_ButLeavesDueOnesAlone()
    {
        var repos = CreateRepositories();
        var waiting = (await AddContactRequestAsync(repos, "a@example.test")).ContactRequestId;
        var due = (await AddContactRequestAsync(repos, "b@example.test")).ContactRequestId;
        var failed = (await AddContactRequestAsync(repos, "c@example.test")).ContactRequestId;
        await repos.ContactRequestEmails.RescheduleAsync(waiting, 3, Now.AddHours(1), "Fehler");
        await repos.ContactRequestEmails.RescheduleAsync(due, 1, Now, "Fehler");
        await repos.ContactRequestEmails.MarkFailedAsync(failed, 6, Now, "Fehler");

        var ids = await repos.ContactRequestEmails.RequeueFailedAsync(Now);

        Assert.Equal([waiting, failed], ids);
        var waitingMail = (await repos.ContactRequestEmails.GetAsync(waiting))!;
        Assert.Equal((0, Now, (string?)null), (waitingMail.AttemptCount, waitingMail.NextAttemptAt, waitingMail.LastError));
        Assert.Equal(1, (await repos.ContactRequestEmails.GetAsync(due))!.AttemptCount);
    }

    [Fact]
    public async Task RequeueFailed_WithALastError_LeavesWaitingMailsAlone()
    {
        var repos = CreateRepositories();
        var waiting = (await AddContactRequestAsync(repos)).ContactRequestId;
        await repos.ContactRequestEmails.RescheduleAsync(waiting, 1, Now.AddHours(1), "Keine Kontaktadresse eingestellt.");

        Assert.Empty(await repos.ContactRequestEmails.RequeueFailedAsync(Now, "Keine Kontaktadresse eingestellt."));
        Assert.Equal(Now.AddHours(1), (await repos.ContactRequestEmails.GetAsync(waiting))!.NextAttemptAt);
    }

    [Fact]
    public async Task RequeueFailed_CalledTwiceAtOnce_ReportsEveryMailExactlyOnce()
    {
        var repos = CreateRepositories();
        var all = new List<int>();
        for (var i = 0; i < 30; i++)
        {
            var id = (await AddContactRequestAsync(repos, $"besucher{i}@example.test")).ContactRequestId;
            await repos.ContactRequestEmails.MarkFailedAsync(id, 6, Now, "Fehler");
            all.Add(id);
        }

        var results = await Task.WhenAll(
            Task.Run(() => repos.ContactRequestEmails.RequeueFailedAsync(Now)),
            Task.Run(() => repos.ContactRequestEmails.RequeueFailedAsync(Now)));

        Assert.Empty(results[0].Intersect(results[1]));
        Assert.Equal(all, results[0].Concat(results[1]).Order());
    }

    [Fact]
    public async Task RequeueFailed_MakesOnlyFailedMailsPendingAgain_AndReturnsTheirIds()
    {
        var repos = CreateRepositories();
        var failed1 = await AddContactRequestAsync(repos, "a@example.test");
        var sent = await AddContactRequestAsync(repos, "b@example.test");
        var failed2 = await AddContactRequestAsync(repos, "c@example.test");
        await repos.ContactRequestEmails.MarkFailedAsync(failed1.ContactRequestId, 6, Now, "Fehler");
        await repos.ContactRequestEmails.MarkFailedAsync(failed2.ContactRequestId, 1, Now, "Keine Kontaktadresse eingestellt.");
        await repos.ContactRequestEmails.MarkSentAsync(sent.ContactRequestId, Now);

        var ids = await repos.ContactRequestEmails.RequeueFailedAsync(Now.AddHours(1));

        Assert.Equal([failed1.ContactRequestId, failed2.ContactRequestId], ids);
        var due = await repos.ContactRequestEmails.GetDueAsync(Now.AddHours(1), 10);
        Assert.Equal([failed1.ContactRequestId, failed2.ContactRequestId], due.Select(e => e.ContactRequestId));
        Assert.All(due, e => Assert.Equal(0, e.AttemptCount));
        Assert.Equal(ContactRequestEmailStatus.Sent, (await repos.ContactRequestEmails.GetAsync(sent.ContactRequestId))!.Status);
        Assert.Empty(await repos.ContactRequestEmails.RequeueFailedAsync(Now.AddHours(2)));
    }

    [Fact]
    public async Task RequeueFailed_WithALastError_OnlyRequeuesTheMailsThatFailedWithExactlyThatError()
    {
        var repos = CreateRepositories();
        var waiting = await AddContactRequestAsync(repos, "a@example.test");
        var other = await AddContactRequestAsync(repos, "b@example.test");
        await repos.ContactRequestEmails.MarkFailedAsync(waiting.ContactRequestId, 0, Now, "Keine Kontaktadresse eingestellt.");
        await repos.ContactRequestEmails.MarkFailedAsync(other.ContactRequestId, 6, Now, "TimeoutException: timeout");

        var ids = await repos.ContactRequestEmails.RequeueFailedAsync(Now.AddHours(1), "Keine Kontaktadresse eingestellt.");

        Assert.Equal([waiting.ContactRequestId], ids);
        Assert.Equal(ContactRequestEmailStatus.Pending, (await repos.ContactRequestEmails.GetAsync(waiting.ContactRequestId))!.Status);
        Assert.Equal(ContactRequestEmailStatus.Failed, (await repos.ContactRequestEmails.GetAsync(other.ContactRequestId))!.Status);
    }
}
