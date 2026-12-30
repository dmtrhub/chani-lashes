using System.Globalization;
using System.Net;
using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Options;
using ChaniLashes.Application.Common.Time;

namespace ChaniLashes.Application.Common.Email;

public sealed record RenderedEmail(
    string Subject,
    string HtmlBody,
    string TextBody,
    string? CancellationUrl = null);

public static class EmailTemplateBuilder
{
    private const string BgChampagne = "#FAF6F0";
    private const string CardWhite = "#FFFFFF";
    private const string BorderWarm = "#E8DFD3";
    private const string TextEspresso = "#2C221E";
    private const string TextMuted = "#6E5D55";
    private const string AccentBronze = "#B08968";
    private const string AccentBronzeSoft = "#F3ECE3";
    private const string SerifFont = "'Playfair Display', Georgia, 'Times New Roman', serif";
    private const string SansFont = "'Inter', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif";

    private static readonly CultureInfo SerbianLatin = CreateSerbianLatinCulture();

    public static string BuildCancellationUrl(string frontendBaseUrl, string rawToken)
    {
        if (string.IsNullOrWhiteSpace(frontendBaseUrl))
            throw new ArgumentException("Frontend base URL is required.", nameof(frontendBaseUrl));

        if (string.IsNullOrWhiteSpace(rawToken))
            throw new ArgumentException("Cancellation token is required.", nameof(rawToken));

        var trimmedBase = frontendBaseUrl.Trim().TrimEnd('/');
        var encodedToken = Uri.EscapeDataString(rawToken.Trim());
        return $"{trimmedBase}/otkazi?token={encodedToken}";
    }

    public static RenderedEmail BuildBookingConfirmation(
        BookingConfirmationEmail email,
        EmailOptions options)
    {
        var localStart = SalonTimeZone.ToBelgradeLocal(email.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(email.TreatmentEndAtUtc);
        var dateText = FormatLocalDate(localStart);
        var timeRange = $"{localStart:HH:mm} – {localEnd:HH:mm}";
        var priceText = FormatPriceRsd(email.PriceRsd);
        var durationText = $"{email.DurationMinutes} min";
        var cancelUrl = BuildCancellationUrl(options.FrontendBaseUrl, email.RawCancellationToken);
        var prepNotes = GetPreparationNotes(email.ServiceName);

        var subject = $"Potvrda termina – {email.ServiceName} ({dateText} u {localStart:HH:mm})";

        var bodyHtml = $"""
            <p style="margin:0 0 16px;font-size:15px;line-height:1.6;color:{TextEspresso};">
              Draga {Enc(email.ClientFullName)},
            </p>
            <p style="margin:0 0 24px;font-size:15px;line-height:1.6;color:{TextMuted};">
              Hvala ti na poverenju! Tvoj termin u salonu <strong style="color:{TextEspresso};">{Enc(options.SalonName)}</strong> je uspešno potvrđen. Radujemo se tvom dolasku.
            </p>

            {BuildDetailsCard([
                ("Usluga", email.ServiceName),
                ("Datum", dateText),
                ("Vreme", $"{timeRange} (Europe/Belgrade)"),
                ("Trajanje", durationText),
                ("Cena", priceText),
                ("Lokacija", options.SalonLocation)
            ])}

            <div style="margin:24px 0;padding:18px 20px;background-color:{AccentBronzeSoft};border-left:3px solid {AccentBronze};border-radius:6px;">
              <p style="margin:0 0 8px;font-family:{SerifFont};font-size:16px;font-weight:600;color:{TextEspresso};">
                Kratke smernice za pripremu
              </p>
              <ul style="margin:0;padding-left:18px;font-size:14px;line-height:1.6;color:{TextMuted};">
                {string.Join("\n", prepNotes.Select(n => $"<li style=\"margin-bottom:4px;\">{Enc(n)}</li>"))}
              </ul>
            </div>

            <p style="margin:0 0 22px;font-size:14px;line-height:1.6;color:{TextMuted};">
              U prilogu ovog emaila nalazi se fajl <strong style="color:{TextEspresso};">termin.ics</strong> – klikni na njega da jednim dodirom dodaš termin u svoj kalendar.
            </p>

            <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:28px 0 20px;width:100%;">
              <tr>
                <td align="center">
                  <a href="{Enc(cancelUrl)}"
                     style="display:inline-block;padding:13px 30px;background-color:{AccentBronze};color:#FFFFFF;font-family:{SansFont};font-size:14px;font-weight:600;text-decoration:none;border-radius:999px;letter-spacing:0.3px;">
                    Otkaži termin
                  </a>
                </td>
              </tr>
            </table>

            <p style="margin:0;font-size:12px;line-height:1.6;color:{TextMuted};text-align:center;">
              Ako želiš da promeniš ili otkažeš termin, klikni na dugme iznad (otvara se stranica za potvrdu otkazivanja).<br/>
              Ukoliko dugme ne radi, kopiraj ovaj link u pretraživač:<br/>
              <a href="{Enc(cancelUrl)}" style="color:{AccentBronze};word-break:break-all;">{Enc(cancelUrl)}</a>
            </p>
            """;

        var html = WrapLayout("Potvrda rezervacije", bodyHtml, options);

        var text = $"""
            Draga {email.ClientFullName},

            Tvoj termin u salonu {options.SalonName} je uspešno potvrđen.

            Usluga: {email.ServiceName}
            Datum: {dateText}
            Vreme: {timeRange} (Europe/Belgrade)
            Trajanje: {durationText}
            Cena: {priceText}
            Lokacija: {options.SalonLocation}

            Kratke smernice za pripremu:
            {string.Join("\n", prepNotes.Select(n => $"- {n}"))}

            U prilogu se nalazi termin.ics za dodavanje termina u kalendar.

            Ako želiš da otkažeš termin, poseti sledeći link i potvrdi otkazivanje:
            {cancelUrl}

            Vidimo se!
            {options.SalonName} ({options.InstagramHandle})
            """;

        return new RenderedEmail(subject, html, text, cancelUrl);
    }

    public static RenderedEmail BuildBookingReminder(
        BookingReminderEmail email,
        EmailOptions options)
    {
        var localStart = SalonTimeZone.ToBelgradeLocal(email.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(email.TreatmentEndAtUtc);
        var dateText = FormatLocalDate(localStart);
        var timeRange = $"{localStart:HH:mm} – {localEnd:HH:mm}";
        var durationText = $"{email.DurationMinutes} min";

        var subject = $"Podsetnik: tvoj termin za {email.ServiceName} je za oko 1 sat ({localStart:HH:mm})";

        var bodyHtml = $"""
            <p style="margin:0 0 16px;font-size:15px;line-height:1.6;color:{TextEspresso};">
              Draga {Enc(email.ClientFullName)},
            </p>
            <p style="margin:0 0 24px;font-size:15px;line-height:1.6;color:{TextMuted};">
              Ljubazno te podsećamo da tvoj termin u salonu <strong style="color:{TextEspresso};">{Enc(options.SalonName)}</strong> počinje za otprilike <strong style="color:{TextEspresso};">1 sat</strong>. Jedva čekamo da te vidimo!
            </p>

            {BuildDetailsCard([
                ("Usluga", email.ServiceName),
                ("Datum", dateText),
                ("Vreme", $"{timeRange} (Europe/Belgrade)"),
                ("Trajanje", durationText),
                ("Lokacija", options.SalonLocation)
            ])}

            <p style="margin:24px 0 0;font-size:14px;line-height:1.6;color:{TextMuted};">
              Molimo te da dođeš 5 minuta ranije kako bismo počele na vreme. Ako kasniš ili imaš pitanje, slobodno nam piši na Instagramu <strong style="color:{TextEspresso};">{Enc(options.InstagramHandle)}</strong>.
            </p>
            """;

        var html = WrapLayout("Podsetnik za termin", bodyHtml, options);

        var text = $"""
            Draga {email.ClientFullName},

            Ljubazno te podsećamo da tvoj termin u salonu {options.SalonName} počinje za oko 1 sat.

            Usluga: {email.ServiceName}
            Datum: {dateText}
            Vreme: {timeRange} (Europe/Belgrade)
            Trajanje: {durationText}
            Lokacija: {options.SalonLocation}

            Molimo te da dođeš 5 minuta ranije. Za sve informacije piši nam na Instagramu {options.InstagramHandle}.

            Vidimo se uskoro!
            {options.SalonName}
            """;

        return new RenderedEmail(subject, html, text);
    }

    public static RenderedEmail BuildBookingCancelled(
        BookingCancelledEmail email,
        EmailOptions options)
    {
        var localStart = SalonTimeZone.ToBelgradeLocal(email.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(email.TreatmentEndAtUtc);
        var dateText = FormatLocalDate(localStart);
        var timeRange = $"{localStart:HH:mm} – {localEnd:HH:mm}";
        var bookingUrl = options.FrontendBaseUrl.Trim().TrimEnd('/');

        var subject = $"Termin otkazan – {email.ServiceName} ({dateText} u {localStart:HH:mm})";

        var bodyHtml = $"""
            <p style="margin:0 0 16px;font-size:15px;line-height:1.6;color:{TextEspresso};">
              Draga {Enc(email.ClientFullName)},
            </p>
            <p style="margin:0 0 24px;font-size:15px;line-height:1.6;color:{TextMuted};">
              Potvrđujemo da je tvoj termin u salonu <strong style="color:{TextEspresso};">{Enc(options.SalonName)}</strong> uspešno otkazan i da je vreme ponovo oslobođeno.
            </p>

            {BuildDetailsCard([
                ("Usluga", email.ServiceName),
                ("Datum", dateText),
                ("Prvobitno vreme", $"{timeRange} (Europe/Belgrade)"),
                ("Status", "Otkazan")
            ])}

            <p style="margin:24px 0 22px;font-size:14px;line-height:1.6;color:{TextMuted};">
              Kada budeš spremna za novi termin, uvek možeš izabrati slobodno vreme na našem sajtu ili nam se javiti na Instagramu <strong style="color:{TextEspresso};">{Enc(options.InstagramHandle)}</strong>.
            </p>

            <table role="presentation" cellpadding="0" cellspacing="0" border="0" style="margin:12px 0 8px;width:100%;">
              <tr>
                <td align="center">
                  <a href="{Enc(bookingUrl)}"
                     style="display:inline-block;padding:12px 28px;border:1px solid {AccentBronze};color:{AccentBronze};font-family:{SansFont};font-size:14px;font-weight:600;text-decoration:none;border-radius:999px;">
                    Zakaži novi termin
                  </a>
                </td>
              </tr>
            </table>
            """;

        var html = WrapLayout("Termin je otkazan", bodyHtml, options);

        var text = $"""
            Draga {email.ClientFullName},

            Potvrđujemo da je tvoj termin u salonu {options.SalonName} uspešno otkazan.

            Usluga: {email.ServiceName}
            Datum: {dateText}
            Prvobitno vreme: {timeRange} (Europe/Belgrade)
            Status: Otkazan

            Kada poželiš novi termin, poseti {bookingUrl} ili nam piši na Instagramu {options.InstagramHandle}.

            Srdačan pozdrav,
            {options.SalonName}
            """;

        return new RenderedEmail(subject, html, text);
    }

    public static RenderedEmail BuildAdminNotification(
        AdminAppointmentNotificationEmail email,
        EmailOptions options)
    {
        var localStart = SalonTimeZone.ToBelgradeLocal(email.StartAtUtc);
        var localEnd = SalonTimeZone.ToBelgradeLocal(email.TreatmentEndAtUtc);
        var dateText = FormatLocalDate(localStart);
        var timeRange = $"{localStart:HH:mm} – {localEnd:HH:mm}";
        var isCreated = email.Type == AdminNotificationType.AppointmentCreated;

        var badgeText = isCreated ? "NOVA REZERVACIJA" : "OTKAZAN TERMIN";
        var heading = isCreated ? "Novo zakazivanje" : "Termin je otkazan";
        var subject = isCreated
            ? $"[Novo] {email.ServiceName} – {email.ClientFullName} ({dateText} {localStart:HH:mm})"
            : $"[Otkazano] {email.ServiceName} – {email.ClientFullName} ({dateText} {localStart:HH:mm})";
        var intro = isCreated
            ? "Klijentkinja je upravo zakazala novi termin putem online forme."
            : "Klijentkinja je otkazala svoj termin putem linka za otkazivanje. Termin je ponovo slobodan u kalendaru.";

        var rows = new List<(string Label, string Value)>
        {
            ("Usluga", email.ServiceName),
            ("Datum", dateText),
            ("Vreme", $"{timeRange} (Europe/Belgrade)"),
            ("Klijentkinja", email.ClientFullName),
            ("Telefon", email.ClientPhone),
            ("Email", email.ClientEmail)
        };

        if (isCreated)
        {
            rows.Add(("Trajanje", $"{email.DurationMinutes} min"));
            rows.Add(("Cena", FormatPriceRsd(email.PriceRsd)));
        }

        var bodyHtml = $"""
            <p style="margin:0 0 12px;">
              <span style="display:inline-block;padding:4px 10px;background-color:{AccentBronzeSoft};color:{AccentBronze};font-size:11px;font-weight:700;letter-spacing:0.8px;border-radius:999px;">
                {badgeText}
              </span>
            </p>
            <p style="margin:0 0 22px;font-size:15px;line-height:1.6;color:{TextMuted};">
              {Enc(intro)}
            </p>

            {BuildDetailsCard(rows)}
            """;

        var html = WrapLayout(heading, bodyHtml, options);

        var text = $"""
            [{badgeText}] {heading}

            {intro}

            {string.Join("\n", rows.Select(r => $"{r.Label}: {r.Value}"))}
            """;

        return new RenderedEmail(subject, html, text);
    }

    public static string FormatPriceRsd(int priceRsd)
        => $"{priceRsd.ToString("N0", SerbianLatin)} RSD";

    public static string FormatLocalDate(DateTimeOffset belgradeLocal)
        => belgradeLocal.ToString("dd.MM.yyyy.", CultureInfo.InvariantCulture);

    private static string WrapLayout(string heading, string innerHtml, EmailOptions options)
    {
        return $"""
            <!DOCTYPE html>
            <html lang="sr">
            <head>
              <meta charset="utf-8" />
              <meta name="viewport" content="width=device-width, initial-scale=1.0" />
              <title>{Enc(heading)} – {Enc(options.SalonName)}</title>
            </head>
            <body style="margin:0;padding:0;background-color:{BgChampagne};font-family:{SansFont};color:{TextEspresso};-webkit-font-smoothing:antialiased;">
              <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%" style="background-color:{BgChampagne};padding:32px 16px;">
                <tr>
                  <td align="center">
                    <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%" style="max-width:560px;background-color:{CardWhite};border:1px solid {BorderWarm};border-radius:16px;overflow:hidden;">
                      <tr>
                        <td style="padding:32px 32px 24px;text-align:center;border-bottom:1px solid {BorderWarm};background-color:{CardWhite};">
                          <p style="margin:0 0 6px;font-family:{SerifFont};font-size:28px;font-weight:600;letter-spacing:0.6px;color:{TextEspresso};">
                            {Enc(options.SalonName)}
                          </p>
                          <p style="margin:0;font-size:11px;letter-spacing:2px;text-transform:uppercase;color:{AccentBronze};">
                            spray tan &middot; lash &amp; brow lift
                          </p>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:28px 32px 8px;text-align:center;">
                          <h1 style="margin:0;font-family:{SerifFont};font-size:22px;font-weight:600;color:{TextEspresso};">
                            {Enc(heading)}
                          </h1>
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:16px 32px 32px;">
                          {innerHtml}
                        </td>
                      </tr>
                      <tr>
                        <td style="padding:20px 32px;background-color:{BgChampagne};border-top:1px solid {BorderWarm};text-align:center;">
                          <p style="margin:0 0 4px;font-size:12px;color:{TextEspresso};font-weight:600;">
                            {Enc(options.SalonName)}
                          </p>
                          <p style="margin:0;font-size:12px;color:{TextMuted};">
                            {Enc(options.SalonLocation)} &middot; Instagram: {Enc(options.InstagramHandle)}
                          </p>
                        </td>
                      </tr>
                    </table>
                  </td>
                </tr>
              </table>
            </body>
            </html>
            """;
    }

    private static string BuildDetailsCard(IReadOnlyList<(string Label, string Value)> rows)
    {
        var rowsHtml = string.Join("\n", rows.Select((row, index) =>
        {
            var borderStyle = index == rows.Count - 1
                ? string.Empty
                : $"border-bottom:1px solid {BorderWarm};";

            return $"""
                <tr>
                  <td style="padding:10px 0;{borderStyle}font-size:13px;color:{TextMuted};width:38%;vertical-align:top;">
                    {Enc(row.Label)}
                  </td>
                  <td style="padding:10px 0;{borderStyle}font-size:14px;font-weight:600;color:{TextEspresso};text-align:right;vertical-align:top;">
                    {Enc(row.Value)}
                  </td>
                </tr>
                """;
        }));

        return $"""
            <table role="presentation" cellpadding="0" cellspacing="0" border="0" width="100%"
                   style="background-color:{BgChampagne};border:1px solid {BorderWarm};border-radius:12px;padding:6px 20px;">
              {rowsHtml}
            </table>
            """;
    }

    private static IReadOnlyList<string> GetPreparationNotes(string serviceName)
    {
        var normalized = serviceName.ToLowerInvariant();

        if (normalized.Contains("tan", StringComparison.Ordinal) || normalized.Contains("spray", StringComparison.Ordinal))
        {
            return
            [
                "Dan pre tretmana uradi blagi piling kože.",
                "Na termin dođi bez losiona, ulja, parfema i dezodoransa na koži.",
                "Ponesi tamniju, komotnu odeću za posle tretmana."
            ];
        }

        if (normalized.Contains("lash", StringComparison.Ordinal) || normalized.Contains("brow", StringComparison.Ordinal) || normalized.Contains("trep", StringComparison.Ordinal) || normalized.Contains("obrv", StringComparison.Ordinal))
        {
            return
            [
                "Na termin dođi bez maskare i šminke oko očiju.",
                "Ako nosiš sočiva, preporučujemo da ih skineš pre tretmana.",
                "Nakon tretmana izbegavaj vlagu i paru narednih 24 sata."
            ];
        }

        return
        [
            "Molimo te da dođeš 5 minuta pre zakazanog termina.",
            "Dođi bez šminke ili preparata na zoni tretmana.",
            "Za sva pitanja slobodno nam piši na Instagramu."
        ];
    }

    private static string Enc(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);

    private static CultureInfo CreateSerbianLatinCulture()
    {
        var culture = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        culture.NumberFormat.NumberGroupSeparator = ".";
        culture.NumberFormat.NumberDecimalSeparator = ",";
        return culture;
    }
}
