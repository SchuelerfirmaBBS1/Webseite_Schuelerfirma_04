using Schuelerfirma.Api.Controllers;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Tests;

public class ExactEnumTests
{
    [Theory]
    [InlineData("New", true, ContactRequestStatus.New)]
    [InlineData("InProgress", true, ContactRequestStatus.InProgress)]
    [InlineData("Done", true, ContactRequestStatus.Done)]
    [InlineData("done", false, default(ContactRequestStatus))]
    [InlineData("1", false, default(ContactRequestStatus))]
    [InlineData("42", false, default(ContactRequestStatus))]
    [InlineData(" New", false, default(ContactRequestStatus))]
    [InlineData("New,Done", false, default(ContactRequestStatus))]
    [InlineData("", false, default(ContactRequestStatus))]
    [InlineData(null, false, default(ContactRequestStatus))]
    public void TryParse_AcceptsOnlyTheExactNames(string? value, bool expected, ContactRequestStatus status)
    {
        Assert.Equal(expected, ExactEnum.TryParse<ContactRequestStatus>(value, out var parsed));
        Assert.Equal(status, parsed);
    }

    [Fact]
    public void AllowedMessage_ListsTheNamesInGerman()
    {
        Assert.Equal("Erlaubt sind New, InProgress und Done.", ExactEnum.AllowedMessage<ContactRequestStatus>());
        Assert.Equal("Erlaubt sind Pending, Sent und Failed.", ExactEnum.AllowedMessage<ContactRequestEmailStatus>());
    }
}
