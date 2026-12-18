using Microsoft.Extensions.Options;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>How the connection to the mail server is secured.</summary>
public enum SmtpSecurity
{
    /// <summary>Plain connection that is upgraded with STARTTLS (usually port 587). TLS is required.</summary>
    StartTls,

    /// <summary>TLS from the first byte (usually port 465).</summary>
    SslOnConnect,

    /// <summary>No encryption. Only in Development, for a local test mail server; refused everywhere else.</summary>
    None,
}

/// <summary>
/// Connection to the mail server (section <c>Smtp</c>). <see cref="Username"/> and <see cref="Password"/> only come from
/// user-secrets or environment variables, never from <c>appsettings.json</c>.
/// </summary>
public sealed class SmtpOptions
{
    /// <summary>Configuration section.</summary>
    public const string SectionName = "Smtp";

    /// <summary>Host name of the mail server. Without it, Development only logs the mails.</summary>
    public string? Host { get; set; }

    /// <summary>Port of the mail server.</summary>
    public int Port { get; set; } = 587;

    /// <summary>Encryption of the connection.</summary>
    public SmtpSecurity Security { get; set; } = SmtpSecurity.StartTls;

    /// <summary>Login name, or empty when the server needs no login.</summary>
    public string? Username { get; set; }

    /// <summary>Password of <see cref="Username"/>.</summary>
    public string? Password { get; set; }

    /// <summary>Fixed sender address of every mail (an address of the student company, never the visitor's).</summary>
    public string? From { get; set; }

    /// <summary>Display name of the sender.</summary>
    public string FromName { get; set; } = "Webseite Schülerfirma";

    /// <summary>Timeout of connecting and sending.</summary>
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);

    /// <summary>Whether a mail server is configured.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);
}

/// <summary>
/// Checks <see cref="SmtpOptions"/> on start. Outside Development a mail server is mandatory; without it the application
/// does not start (like without a database), because contact requests would otherwise never reach anyone.
/// </summary>
public sealed class SmtpOptionsValidator(IHostEnvironment environment) : IValidateOptions<SmtpOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, SmtpOptions options)
    {
        if (!options.IsConfigured)
        {
            return environment.IsDevelopment()
                ? ValidateOptionsResult.Success
                : ValidateOptionsResult.Fail("Smtp:Host is required outside Development (mail server for the contact form).");
        }

        List<string> failures = [];
        if (options.Port is < 1 or > 65535)
        {
            failures.Add("Smtp:Port must be between 1 and 65535.");
        }

        if (options.Security == SmtpSecurity.None && !environment.IsDevelopment())
        {
            // Password and every contact request would cross the internet in plain text.
            failures.Add("Smtp:Security = None is only allowed in Development; use StartTls or SslOnConnect.");
        }

        if (!new MailAddressRules().IsDeliverable(options.From))
        {
            failures.Add("Smtp:From must be a plain e-mail address (the fixed sender).");
        }

        if (!string.IsNullOrEmpty(options.Username) && string.IsNullOrEmpty(options.Password))
        {
            failures.Add("Smtp:Password is required when Smtp:Username is set.");
        }

        if (options.FromName.Any(char.IsControl))
        {
            failures.Add("Smtp:FromName must be a single line.");
        }

        if (options.Timeout <= TimeSpan.Zero)
        {
            failures.Add("Smtp:Timeout must be positive.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
