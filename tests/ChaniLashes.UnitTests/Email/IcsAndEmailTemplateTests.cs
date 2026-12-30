using ChaniLashes.Application.Common.Email;
using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Options;

namespace ChaniLashes.UnitTests.Email;

public sealed class IcsAndEmailTemplateTests
{
    private static readonly EmailOptions DefaultOptions = new()
    {
        SmtpHost = "localhost",
        SmtpPort = 1025,
        FromEmail = "noreply@chanilashes.local",
        FromName = "Chani Lashes",
        AdminEmail = "admin@chanilashes.local",
        FrontendBaseUrl = "http://localhost:5173/",
        SalonName = "Chani Lashes",
        SalonLocation = "Chani Lashes Studio, Beograd",
        InstagramHandle = "@chanilashes"
    };

    [Fact]
    public void IcsCalendarGenerator_IncludesRequiredFieldsAndUtcFormat()
    {
        var appointmentId = Guid.Parse("11111111-2222-3333-4444-555555555555");
        var startLocalOffset = new DateTimeOffset(2027, 2, 1, 10, 0, 0, TimeSpan.FromHours(1)); // 09:00Z
        var endLocalOffset = new DateTimeOffset(2027, 2, 1, 10, 45, 0, TimeSpan.FromHours(1));  // 09:45Z
        var dtStamp = new DateTimeOffset(2027, 1, 30, 12, 30, 45, TimeSpan.Zero);

        var ics = IcsCalendarGenerator.Generate(
            appointmentId: appointmentId,
            summary: "Chani Lashes – Spray Tan",
            description: "Usluga: Spray Tan\nNapomena: bez losiona, ulja; parfema",
            location: "Kralja Petra 10, Beograd",
            startAtUtc: startLocalOffset,
            endAtUtc: endLocalOffset,
            dtStampUtc: dtStamp,
            calendarProductId: "Chani Lashes",
            calendarUidDomain: "chanilashes");

        // RFC 5545 requires CRLF line endings
        Assert.Contains("\r\n", ics);
        // Unfold continuation lines so assertions are resilient to 75-octet folding
        var unfolded = ics.Replace("\r\n ", string.Empty, StringComparison.Ordinal);

        Assert.StartsWith("BEGIN:VCALENDAR\r\n", unfolded);
        Assert.EndsWith("END:VCALENDAR\r\n", unfolded);
        Assert.Contains("VERSION:2.0\r\n", unfolded);
        Assert.Contains("BEGIN:VEVENT\r\n", unfolded);
        Assert.Contains("END:VEVENT\r\n", unfolded);
        Assert.Contains($"UID:{appointmentId:N}@chanilashes\r\n", unfolded);
        Assert.Contains("DTSTAMP:20270130T123045Z\r\n", unfolded);
        Assert.Contains("DTSTART:20270201T090000Z\r\n", unfolded);
        Assert.Contains("DTEND:20270201T094500Z\r\n", unfolded);
        Assert.Contains("SUMMARY:Chani Lashes – Spray Tan\r\n", unfolded);
        Assert.Contains("DESCRIPTION:Usluga: Spray Tan\\nNapomena: bez losiona\\, ulja\\; parfema\r\n", unfolded);
        Assert.Contains("LOCATION:Kralja Petra 10\\, Beograd\r\n", unfolded);
        Assert.Contains("STATUS:CONFIRMED\r\n", unfolded);
    }

    [Fact]
    public void IcsCalendarGenerator_ThrowsWhenEndTimeIsNotAfterStartTime()
    {
        var start = DateTimeOffset.UtcNow;

        Assert.Throws<ArgumentException>(() =>
            IcsCalendarGenerator.Generate(
                Guid.NewGuid(),
                "Spray Tan",
                "Opis",
                "Beograd",
                start,
                start));
    }

    [Fact]
    public void BuildCancellationUrl_TrimsTrailingSlashAndIncludesRawToken()
    {
        const string rawToken = "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789-_abcde";

        var urlWithSlash = EmailTemplateBuilder.BuildCancellationUrl("https://chanilashes.rs/", rawToken);
        var urlWithoutSlash = EmailTemplateBuilder.BuildCancellationUrl("https://chanilashes.rs", rawToken);

        Assert.Equal($"https://chanilashes.rs/otkazi?token={rawToken}", urlWithSlash);
        Assert.Equal(urlWithSlash, urlWithoutSlash);
    }

    [Fact]
    public void BuildBookingConfirmation_ContainsCancellationLinkBelgradeTimePriceAndEscapedClientName()
    {
        const string rawToken = "rawToken_123-abcXYZ";
        // Summer DST in Belgrade (CEST = UTC+2): 10:00Z -> 12:00 local
        var email = new BookingConfirmationEmail(
            AppointmentId: Guid.NewGuid(),
            ServiceName: "Lash Lift",
            DurationMinutes: 60,
            PriceRsd: 3500,
            ClientFullName: "Ana <script>alert(1)</script>",
            ClientEmail: "ana@example.com",
            StartAtUtc: new DateTimeOffset(2027, 7, 15, 10, 0, 0, TimeSpan.Zero),
            TreatmentEndAtUtc: new DateTimeOffset(2027, 7, 15, 11, 0, 0, TimeSpan.Zero),
            RawCancellationToken: rawToken);

        var rendered = EmailTemplateBuilder.BuildBookingConfirmation(email, DefaultOptions);

        var expectedUrl = $"http://localhost:5173/otkazi?token={rawToken}";
        Assert.Equal(expectedUrl, rendered.CancellationUrl);
        Assert.Contains(expectedUrl, rendered.HtmlBody);
        Assert.Contains(expectedUrl, rendered.TextBody);
        Assert.Contains("Otkaži termin", rendered.HtmlBody);
        Assert.Contains("Lash Lift", rendered.HtmlBody);
        Assert.Contains("15.07.2027.", rendered.HtmlBody);
        Assert.Contains("12:00 – 13:00", rendered.HtmlBody);
        Assert.Contains("60 min", rendered.HtmlBody);
        Assert.Contains("3.500 RSD", rendered.HtmlBody);
        Assert.Contains("termin.ics", rendered.HtmlBody);
        // Brand palette colors
        Assert.Contains("#FAF6F0", rendered.HtmlBody);
        Assert.Contains("#2C221E", rendered.HtmlBody);
        Assert.Contains("#B08968", rendered.HtmlBody);
        // Raw HTML must be escaped
        Assert.DoesNotContain("<script>", rendered.HtmlBody);
        Assert.Contains("&lt;script&gt;", rendered.HtmlBody);
    }

    [Fact]
    public void BuildBookingReminder_AndCancelled_AndAdminTemplates_RenderExpectedDetails()
    {
        var startUtc = new DateTimeOffset(2027, 2, 1, 14, 0, 0, TimeSpan.Zero); // 15:00 CET
        var endUtc = startUtc.AddMinutes(30);

        var reminder = EmailTemplateBuilder.BuildBookingReminder(
            new BookingReminderEmail(
                Guid.NewGuid(),
                "Spray Tan",
                30,
                3500,
                "Jovana",
                "jovana@example.com",
                startUtc,
                endUtc),
            DefaultOptions);

        Assert.Contains("Spray Tan", reminder.HtmlBody);
        Assert.Contains("15:00 – 15:30", reminder.HtmlBody);
        Assert.Contains(DefaultOptions.SalonLocation, reminder.HtmlBody);

        var cancelled = EmailTemplateBuilder.BuildBookingCancelled(
            new BookingCancelledEmail(
                Guid.NewGuid(),
                "Spray Tan",
                "Jovana",
                "jovana@example.com",
                startUtc,
                endUtc),
            DefaultOptions);

        Assert.Contains("otkazan", cancelled.Subject, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("15:00 – 15:30", cancelled.HtmlBody);

        var admin = EmailTemplateBuilder.BuildAdminNotification(
            new AdminAppointmentNotificationEmail(
                AdminNotificationType.AppointmentCreated,
                Guid.NewGuid(),
                "Spray Tan",
                30,
                3500,
                "Jovana",
                "+381641234567",
                "jovana@example.com",
                startUtc,
                endUtc),
            DefaultOptions);

        Assert.Contains("[Novo]", admin.Subject);
        Assert.Contains("+381641234567", admin.HtmlBody);
        Assert.Contains("3.500 RSD", admin.HtmlBody);
    }
}
