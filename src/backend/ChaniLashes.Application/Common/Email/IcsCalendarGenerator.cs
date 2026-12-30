using System.Globalization;
using System.Text;

namespace ChaniLashes.Application.Common.Email;

public static class IcsCalendarGenerator
{
    public const string FileName = "termin.ics";
    public const string ContentType = "text/calendar; charset=utf-8; method=PUBLISH";

    public static string Generate(
        Guid appointmentId,
        string summary,
        string description,
        string location,
        DateTimeOffset startAtUtc,
        DateTimeOffset endAtUtc,
        DateTimeOffset? dtStampUtc = null,
        string calendarProductId = "Booking Platform",
        string calendarUidDomain = "booking.local")
    {
        if (appointmentId == Guid.Empty)
            throw new ArgumentException("Appointment ID must not be empty.", nameof(appointmentId));

        if (string.IsNullOrWhiteSpace(summary))
            throw new ArgumentException("Summary must not be empty.", nameof(summary));

        var utcStart = startAtUtc.ToUniversalTime();
        var utcEnd = endAtUtc.ToUniversalTime();

        if (utcEnd <= utcStart)
            throw new ArgumentException("End time must be later than start time.", nameof(endAtUtc));

        var stamp = (dtStampUtc ?? DateTimeOffset.UtcNow).ToUniversalTime();

        var lines = new[]
        {
            "BEGIN:VCALENDAR",
            "VERSION:2.0",
            $"PRODID:-//{calendarProductId}//Booking Platform//SR",
            "CALSCALE:GREGORIAN",
            "METHOD:PUBLISH",
            "BEGIN:VEVENT",
            $"UID:{appointmentId:N}@{calendarUidDomain}",
            $"DTSTAMP:{FormatUtc(stamp)}",
            $"DTSTART:{FormatUtc(utcStart)}",
            $"DTEND:{FormatUtc(utcEnd)}",
            $"SUMMARY:{EscapeText(summary.Trim())}",
            $"DESCRIPTION:{EscapeText(description.Trim())}",
            $"LOCATION:{EscapeText(location.Trim())}",
            "STATUS:CONFIRMED",
            "END:VEVENT",
            "END:VCALENDAR"
        };

        var sb = new StringBuilder();
        foreach (var line in lines)
        {
            AppendFoldedLine(sb, line);
        }

        return sb.ToString();
    }

    public static string FormatUtc(DateTimeOffset value)
        => value.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string EscapeText(string value)
        => value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace("\r", "\n", StringComparison.Ordinal)
            .Replace("\n", "\\n", StringComparison.Ordinal)
            .Replace(";", "\\;", StringComparison.Ordinal)
            .Replace(",", "\\,", StringComparison.Ordinal);

    private static void AppendFoldedLine(StringBuilder sb, string line)
    {
        // RFC 5545 §3.1: fold lines longer than 75 octets using CRLF + single space.
        const int maxOctets = 75;
        var currentBytes = 0;
        var firstChunk = true;

        var enumerator = StringInfo.GetTextElementEnumerator(line);
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            var elementBytes = Encoding.UTF8.GetByteCount(element);
            var limit = firstChunk ? maxOctets : maxOctets - 1;

            if (currentBytes + elementBytes > limit && currentBytes > 0)
            {
                sb.Append("\r\n ");
                currentBytes = 0;
                firstChunk = false;
            }

            sb.Append(element);
            currentBytes += elementBytes;
        }

        sb.Append("\r\n");
    }
}
