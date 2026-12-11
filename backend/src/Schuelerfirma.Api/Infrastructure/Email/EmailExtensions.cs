using Microsoft.Extensions.Options;
using Schuelerfirma.Api.Application.ContactRequests;
using Schuelerfirma.Api.Application.Email;

namespace Schuelerfirma.Api.Infrastructure.Email;

/// <summary>
/// Registers the mail delivery of the contact requests.
/// </summary>
public static class EmailExtensions
{
    /// <summary>
    /// Adds the outbox delivery (<see cref="ContactRequestEmailDispatcher"/>) and the mail sender: SMTP when
    /// <c>Smtp:Host</c> is set, otherwise (Development only) <see cref="LoggingEmailSender"/>. Outside Development the
    /// application does not start without a mail server (<see cref="SmtpOptionsValidator"/>).
    /// </summary>
    public static IServiceCollection AddEmailDelivery(this IServiceCollection services)
    {
        services.AddOptions<SmtpOptions>()
            .BindConfiguration(SmtpOptions.SectionName)
            .ValidateOnStart();
        services.AddSingleton<IValidateOptions<SmtpOptions>, SmtpOptionsValidator>();

        services.AddOptions<EmailOutboxOptions>()
            .BindConfiguration(EmailOutboxOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IEmailAddressValidator, MailAddressRules>();
        services.AddSingleton<SmtpEmailSender>();
        services.AddSingleton<LoggingEmailSender>();

        // Chosen when first used, so settings applied after Program.cs read its configuration (tests) still count.
        services.AddSingleton<IEmailSender>(provider =>
            provider.GetRequiredService<IOptions<SmtpOptions>>().Value.IsConfigured
                ? provider.GetRequiredService<SmtpEmailSender>()
                : provider.GetRequiredService<LoggingEmailSender>());

        services.AddSingleton<EmailDeliverySignal>();
        services.AddScoped<ContactRequestService>();
        services.AddScoped<ContactRequestEmailService>();
        services.AddSingleton<ContactRequestEmailDispatcher>();
        services.AddHostedService(provider => provider.GetRequiredService<ContactRequestEmailDispatcher>());
        return services;
    }
}
