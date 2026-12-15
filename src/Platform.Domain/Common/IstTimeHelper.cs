using System.Globalization;
using Platform.Domain.Exceptions;

namespace Platform.Domain.Common;

public static class IstTimeHelper
{
    public static readonly TimeSpan IstOffset = TimeSpan.FromHours(5) + TimeSpan.FromMinutes(30);

    public static (DateTime StartsAtUtc, DateTime EndsAtUtc) ParseIstSlotToUtc(
        DateOnly dateIst,
        TimeOnly startIst,
        TimeOnly endIst,
        DateTime utcNow)
    {
        if (endIst <= startIst)
        {
            throw new DomainException(
                "INVALID_INTERVIEW_SLOT",
                "Interview end time must be after start time.",
                400,
                new Dictionary<string, string[]> { ["endTimeIst"] = ["End time must be after start time."] });
        }

        var startUtc = new DateTimeOffset(dateIst.ToDateTime(startIst), IstOffset).UtcDateTime;
        var endUtc = new DateTimeOffset(dateIst.ToDateTime(endIst), IstOffset).UtcDateTime;

        var todayIst = DateOnly.FromDateTime(utcNow.Add(IstOffset));
        if (dateIst < todayIst || startUtc <= utcNow)
        {
            throw new DomainException(
                "INTERVIEW_IN_PAST",
                "Interview date and start time cannot be in the past.",
                400,
                new Dictionary<string, string[]> { ["interviewDate"] = ["Interview slot cannot be in the past."] });
        }

        return (startUtc, endUtc);
    }

    public static string FormatIstDate(DateTime utcDateTime)
    {
        var ist = DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc).Add(IstOffset);
        return ist.ToString("dd-MM-yyyy", CultureInfo.InvariantCulture);
    }

    public static string FormatIstTimeRange(DateTime startsAtUtc, DateTime endsAtUtc)
    {
        var startIst = DateTime.SpecifyKind(startsAtUtc, DateTimeKind.Utc).Add(IstOffset);
        var endIst = DateTime.SpecifyKind(endsAtUtc, DateTimeKind.Utc).Add(IstOffset);
        return $"{startIst.ToString("hh:mm tt", CultureInfo.InvariantCulture)} to {endIst.ToString("hh:mm tt", CultureInfo.InvariantCulture)} IST";
    }

    public static DateOnly ParseFutureOrTodayIstDate(string rawDate, DateTime utcNow, string fieldName = "joiningDate")
    {
        if (!DateOnly.TryParseExact(
            rawDate.Trim(),
            ["yyyy-MM-dd", "dd-MM-yyyy"],
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var parsed))
        {
            throw new DomainException(
                "VALIDATION_ERROR",
                "Invalid date format.",
                400,
                new Dictionary<string, string[]> { [fieldName] = ["Provide a valid date (YYYY-MM-DD)."] });
        }

        var todayIst = DateOnly.FromDateTime(utcNow.Add(IstOffset));
        if (parsed < todayIst)
        {
            throw new DomainException(
                "DATE_IN_PAST",
                "Date cannot be in the past.",
                400,
                new Dictionary<string, string[]> { [fieldName] = ["Date cannot be in the past."] });
        }

        return parsed;
    }
}
