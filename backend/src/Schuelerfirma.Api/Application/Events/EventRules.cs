using Schuelerfirma.Api.Application.Products;
using Schuelerfirma.Api.Domain;

namespace Schuelerfirma.Api.Application.Events;

/// <summary>Validation rules for events, used by <see cref="EventService"/>.</summary>
public static class EventRules
{
    /// <summary>Message for an end time without start time.</summary>
    public const string EndTimeWithoutStartTimeMessage = "Eine Endzeit ist nur zusammen mit einer Startzeit möglich.";

    /// <summary>Message for an end day before the start day.</summary>
    public const string EndDateBeforeStartMessage = "Das Ende darf nicht vor dem Beginn liegen.";

    /// <summary>Message for an end time before the start time on the same day.</summary>
    public const string EndTimeBeforeStartMessage = "Die Endzeit darf nicht vor der Startzeit liegen.";

    /// <summary>Message for a time with seconds.</summary>
    public const string WholeMinutesMessage = "Uhrzeiten bitte nur mit Stunden und Minuten angeben.";

    /// <summary>
    /// Normalizes the texts and checks all rules: name and location required (at most 200 characters), description
    /// at most 4000 characters, times in whole minutes, an end time only with a start time, the end never before the
    /// start (an end at exactly the start time is allowed).
    /// </summary>
    /// <returns>The event to store, or the field (property name of <see cref="EventInput"/>) and message of the first error.</returns>
    public static EventCheck Check(EventInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        var name = input.Name?.Trim() ?? string.Empty;
        var location = input.Location?.Trim() ?? string.Empty;
        var description = ProductRules.NormalizeOptional(input.Description);

        if (name.Length == 0)
        {
            return EventCheck.Invalid(nameof(EventInput.Name), "Bitte einen Namen angeben.");
        }

        if (name.Length > Event.NameMaxLength)
        {
            return EventCheck.Invalid(nameof(EventInput.Name), $"Der Name darf höchstens {Event.NameMaxLength} Zeichen lang sein.");
        }

        if (description?.Length > Event.DescriptionMaxLength)
        {
            return EventCheck.Invalid(
                nameof(EventInput.Description), $"Die Beschreibung darf höchstens {Event.DescriptionMaxLength} Zeichen lang sein.");
        }

        if (location.Length == 0)
        {
            return EventCheck.Invalid(nameof(EventInput.Location), "Bitte einen Ort angeben.");
        }

        if (location.Length > Event.LocationMaxLength)
        {
            return EventCheck.Invalid(
                nameof(EventInput.Location), $"Der Ort darf höchstens {Event.LocationMaxLength} Zeichen lang sein.");
        }

        if (!IsWholeMinute(input.StartTime))
        {
            return EventCheck.Invalid(nameof(EventInput.StartTime), WholeMinutesMessage);
        }

        if (!IsWholeMinute(input.EndTime))
        {
            return EventCheck.Invalid(nameof(EventInput.EndTime), WholeMinutesMessage);
        }

        if (input.EndTime is not null && input.StartTime is null)
        {
            return EventCheck.Invalid(nameof(EventInput.EndTime), EndTimeWithoutStartTimeMessage);
        }

        var lastDay = input.EndDate ?? input.StartDate;
        if (lastDay < input.StartDate)
        {
            return EventCheck.Invalid(nameof(EventInput.EndDate), EndDateBeforeStartMessage);
        }

        if (lastDay == input.StartDate && input.EndTime < input.StartTime)
        {
            return EventCheck.Invalid(nameof(EventInput.EndTime), EndTimeBeforeStartMessage);
        }

        return new EventCheck(
            new Event
            {
                Name = name,
                Description = description,
                Location = location,
                StartDate = input.StartDate,
                StartTime = input.StartTime,
                EndDate = input.EndDate,
                EndTime = input.EndTime,
            },
            null,
            null);
    }

    private static bool IsWholeMinute(TimeOnly? time) =>
        time is not { } value || value == new TimeOnly(value.Hour, value.Minute);
}

/// <summary>Result of <see cref="EventRules.Check"/>.</summary>
/// <param name="Event">The normalized event (without id) if the input is valid.</param>
/// <param name="Field">The invalid input (property name of <see cref="EventInput"/>), or <c>null</c>.</param>
/// <param name="Message">German message for <paramref name="Field"/>, or <c>null</c>.</param>
public sealed record EventCheck(Event? Event, string? Field, string? Message)
{
    /// <summary>Whether the input is valid.</summary>
    public bool IsValid => Field is null;

    /// <summary>An input is invalid.</summary>
    public static EventCheck Invalid(string field, string message) => new(null, field, message);
}
