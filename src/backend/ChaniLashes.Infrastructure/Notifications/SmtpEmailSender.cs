using System.Text;
using ChaniLashes.Application.Common.Email;
using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Options;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;

namespace ChaniLashes.Infrastructure.Notifications;

public sealed class SmtpEmailSender(
    IOptions<EmailOptions> options,
    TimeProvider timeProvider,
    ILogger<SmtpEmailSender> logger) : IEmailSender
{
    private readonly EmailOptions _options = options.Value;

    public async Task SendBookingConfirmationAsync(
        BookingConfirmationEmail email,
        CancellationToken cancellationToken = default)
    {
        var rendered = EmailTemplateBuilder.BuildBookingConfirmation(email, _options);

        var icsDescription = string.Join(
            "\n",
            [
                $"Usluga: {email.ServiceName}",
                $"Trajanje: {email.DurationMinutes} min",
                $"Cena: {EmailTemplateBuilder.FormatPriceRsd(email.PriceRsd)}",
                $"Salon: {_options.SalonName} ({_options.InstagramHandle})",
                $"Otkazivanje: {rendered.CancellationUrl}"
            ]);

        var icsContent = IcsCalendarGenerator.Generate(
            appointmentId: email.AppointmentId,
            summary: $"{_options.SalonName} – {email.ServiceName}",
            description: icsDescription,
            location: _options.SalonLocation,
            startAtUtc: email.StartAtUtc,
            endAtUtc: email.TreatmentEndAtUtc,
            dtStampUtc: timeProvider.GetUtcNow(),
            calendarProductId: _options.CalendarProductId,
            calendarUidDomain: _options.CalendarUidDomain);

        var message = CreateBaseMessage(
            recipientName: email.ClientFullName,
            recipientEmail: email.ClientEmail,
            rendered: rendered,
            icsAttachment: icsContent);

        await SendMessageAsync(message, "BookingConfirmation", email.AppointmentId, cancellationToken);
    }

    public async Task SendBookingCancelledAsync(
        BookingCancelledEmail email,
        CancellationToken cancellationToken = default)
    {
        var rendered = EmailTemplateBuilder.BuildBookingCancelled(email, _options);
        var message = CreateBaseMessage(email.ClientFullName, email.ClientEmail, rendered);

        await SendMessageAsync(message, "BookingCancelled", email.AppointmentId, cancellationToken);
    }

    public async Task SendReminderAsync(
        BookingReminderEmail email,
        CancellationToken cancellationToken = default)
    {
        var rendered = EmailTemplateBuilder.BuildBookingReminder(email, _options);
        var message = CreateBaseMessage(email.ClientFullName, email.ClientEmail, rendered);

        await SendMessageAsync(message, "Reminder", email.AppointmentId, cancellationToken);
    }

    public async Task SendAdminNotificationAsync(
        AdminAppointmentNotificationEmail email,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.AdminEmail))
        {
            logger.LogWarning(
                "Skipping admin notification ({NotificationType}) for appointment {AppointmentId}: Email:AdminEmail is not configured.",
                email.Type,
                email.AppointmentId);
            return;
        }

        var rendered = EmailTemplateBuilder.BuildAdminNotification(email, _options);
        var message = CreateBaseMessage(_options.SalonName, _options.AdminEmail, rendered);

        await SendMessageAsync(message, $"AdminNotification:{email.Type}", email.AppointmentId, cancellationToken);
    }

    private MimeMessage CreateBaseMessage(
        string recipientName,
        string recipientEmail,
        RenderedEmail rendered,
        string? icsAttachment = null)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(_options.FromName, _options.FromEmail));
        message.To.Add(new MailboxAddress(recipientName, recipientEmail));
        message.Subject = rendered.Subject;

        var bodyBuilder = new BodyBuilder
        {
            HtmlBody = rendered.HtmlBody,
            TextBody = rendered.TextBody
        };

        if (!string.IsNullOrEmpty(icsAttachment))
        {
            var icsBytes = Encoding.UTF8.GetBytes(icsAttachment);
            var contentType = new ContentType("text", "calendar")
            {
                Charset = "utf-8"
            };
            contentType.Parameters.Add("method", "PUBLISH");

            bodyBuilder.Attachments.Add(IcsCalendarGenerator.FileName, icsBytes, contentType);
        }

        message.Body = bodyBuilder.ToMessageBody();
        return message;
    }

    private async Task SendMessageAsync(
        MimeMessage message,
        string emailKind,
        Guid appointmentId,
        CancellationToken cancellationToken)
    {
        using var smtpClient = new SmtpClient();

        var socketOptions = _options.UseSsl
            ? _options.SmtpPort == 465
                ? SecureSocketOptions.SslOnConnect
                : SecureSocketOptions.StartTls
            : SecureSocketOptions.None;

        await smtpClient.ConnectAsync(_options.SmtpHost, _options.SmtpPort, socketOptions, cancellationToken);

        if (!string.IsNullOrWhiteSpace(_options.SmtpUsername))
        {
            await smtpClient.AuthenticateAsync(
                _options.SmtpUsername,
                _options.SmtpPassword ?? string.Empty,
                cancellationToken);
        }

        await smtpClient.SendAsync(
            FormatOptions.Default,
            new SmtpSendRequest(message),
            cancellationToken);
        await smtpClient.DisconnectAsync(quit: true, cancellationToken);

        logger.LogInformation(
            "Sent {EmailKind} email for appointment {AppointmentId} via {SmtpHost}:{SmtpPort}.",
            emailKind,
            appointmentId,
            _options.SmtpHost,
            _options.SmtpPort);
    }
}
