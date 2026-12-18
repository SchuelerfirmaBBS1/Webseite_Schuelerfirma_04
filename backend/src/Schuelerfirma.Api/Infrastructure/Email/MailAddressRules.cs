using MimeKit;
using Schuelerfirma.Api.Application.Auth;
using Schuelerfirma.Api.Application.Email;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>
/// The one rule for addresses the application sends from or to: the general format rule
/// (<see cref="AccountRules.IsValidEmail"/>) and MimeKit must both read the address exactly as written. Without the
/// second check, addresses like <c>info.@example.org</c> or <c>info@example.org.</c> could be saved but never sent to.
/// </summary>
public sealed class MailAddressRules : IEmailAddressValidator
{
    /// <inheritdoc />
    public bool IsDeliverable(string? address) =>
        AccountRules.IsValidEmail(address) && TryParsePlain(address!, out _);

    /// <summary>
    /// Parses a bare address. Display names, comments, groups and lists are rejected, so a value can never smuggle in
    /// further recipients.
    /// </summary>
    internal static bool TryParsePlain(string address, out MailboxAddress parsed)
    {
        if (MailboxAddress.TryParse(address, out var candidate)
            && string.IsNullOrEmpty(candidate.Name)
            && candidate.Address == address
            && address.Contains('@'))
        {
            parsed = candidate;
            return true;
        }

        parsed = null!;
        return false;
    }
}
