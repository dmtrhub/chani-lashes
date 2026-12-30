using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ChaniLashes.Application.Common.Interfaces;
using ChaniLashes.Application.Common.Security;
using ChaniLashes.Application.Common.Time;
using ChaniLashes.Domain.Entities;
using ChaniLashes.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace ChaniLashes.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class BookingApiTests : IClassFixture<BookingApiTests.BookingTestFactory>
{
    private readonly BookingTestFactory _factory;
    private readonly HttpClient _client;

    private static readonly Guid ActiveServiceId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1");
    private static readonly Guid InactiveServiceId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2");
    private static readonly DateOnly OpenMonday = new(2027, 2, 1); // CET (UTC+1)
    private static readonly DateOnly ClosedSunday = new(2027, 2, 7);
    private static readonly DateOnly UnscheduledMonday = new(2027, 2, 8);

    public BookingApiTests(BookingTestFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetServices_ReturnsOnlyActiveServices()
    {
        var response = await _client.GetAsync("/api/services");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var items = json.RootElement.EnumerateArray().ToList();

        Assert.Single(items);
        Assert.Equal(ActiveServiceId, items[0].GetProperty("id").GetGuid());
        Assert.Equal("Spray Tan", items[0].GetProperty("name").GetString());
        Assert.Equal(30, items[0].GetProperty("durationMinutes").GetInt32());
        Assert.Equal(15, items[0].GetProperty("bufferMinutes").GetInt32());
        Assert.Equal(3500, items[0].GetProperty("priceRsd").GetInt32());
    }

    [Fact]
    public async Task GetAvailability_ReturnsEmptyListForClosedDay_AndExcludesTimeOff()
    {
        var closedResponse = await _client.GetAsync($"/api/availability?serviceId={ActiveServiceId}&date={ClosedSunday:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.OK, closedResponse.StatusCode);
        using var closedJson = JsonDocument.Parse(await closedResponse.Content.ReadAsStringAsync());
        Assert.Equal(0, closedJson.RootElement.GetArrayLength());

        var unscheduledResponse = await _client.GetAsync(
            $"/api/availability?serviceId={ActiveServiceId}&date={UnscheduledMonday:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.OK, unscheduledResponse.StatusCode);
        using var unscheduledJson = JsonDocument.Parse(await unscheduledResponse.Content.ReadAsStringAsync());
        Assert.Empty(unscheduledJson.RootElement.EnumerateArray());

        var directBookingResponse = await _client.PostAsJsonAsync("/api/appointments", new
        {
            serviceId = ActiveServiceId,
            startAtUtc = SalonTimeZone.ToUtc(UnscheduledMonday, new TimeOnly(10, 0)),
            clientFullName = "Klijent Bez Rasporeda",
            clientPhone = "0601234567",
            clientEmail = "unscheduled@example.com"
        });
        Assert.Equal(HttpStatusCode.BadRequest, directBookingResponse.StatusCode);

        // TimeOff seeded on OpenMonday 15:00-16:00 local
        var openResponse = await _client.GetAsync($"/api/availability?serviceId={ActiveServiceId}&date={OpenMonday:yyyy-MM-dd}");
        Assert.Equal(HttpStatusCode.OK, openResponse.StatusCode);
        using var openJson = JsonDocument.Parse(await openResponse.Content.ReadAsStringAsync());

        var times = openJson.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("localStartTime").GetString())
            .ToList();

        Assert.Contains("09:00", times);
        Assert.DoesNotContain("15:00", times);
        Assert.DoesNotContain("15:15", times);
        Assert.Contains("16:00", times);
    }

    [Fact]
    public async Task CreatePreviewAndCancelFlow_WorksEndToEndWithoutCancellingOnGet()
    {
        // 1. Create booking
        _factory.EmailSender.Reset();

        var startAtUtc = SalonTimeZone.ToUtc(OpenMonday, new TimeOnly(10, 0));
        var createPayload = new
        {
            serviceId = ActiveServiceId,
            startAtUtc,
            clientFullName = "Marija Jovanović",
            clientPhone = "064 555-12-34",
            clientEmail = "marija@example.com"
        };

        // 1. Create booking
        var createResponse = await _client.PostAsJsonAsync("/api/appointments", createPayload);
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);

        var createBody = await createResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("cancellationTokenHash", createBody, StringComparison.OrdinalIgnoreCase);

        using var createdJson = JsonDocument.Parse(createBody);
        var appointmentId = createdJson.RootElement.GetProperty("id").GetGuid();
        Assert.Equal("+381645551234", createdJson.RootElement.GetProperty("clientPhone").GetString());
        Assert.Equal("Confirmed", createdJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("10:00", createdJson.RootElement.GetProperty("localStartTime").GetString());
        Assert.Equal("10:30", createdJson.RootElement.GetProperty("localEndTime").GetString());

        // Verify raw token was passed only to email sender, and DB stores only SHA-256 hash
        var rawToken = _factory.EmailSender.LastConfirmation?.RawCancellationToken;
        Assert.False(string.IsNullOrWhiteSpace(rawToken));
        Assert.Equal(1, _factory.EmailSender.AdminNotifications.Count(n => n.Type == AdminNotificationType.AppointmentCreated));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<ChaniLashesDbContext>();
            var saved = await db.Appointments.FindAsync(appointmentId);
            Assert.NotNull(saved);
            Assert.NotEqual(rawToken, saved.CancellationTokenHash);
            Assert.Equal(CancellationTokenHelper.HashToken(rawToken!), saved.CancellationTokenHash);
        }

        // 2. Overlapping booking must return 409 Conflict ProblemDetails
        var overlapResponse = await _client.PostAsJsonAsync("/api/appointments", createPayload with
        {
            startAtUtc = SalonTimeZone.ToUtc(OpenMonday, new TimeOnly(10, 30))
        });
        Assert.Equal(HttpStatusCode.Conflict, overlapResponse.StatusCode);
        Assert.Equal("application/problem+json", overlapResponse.Content.Headers.ContentType?.MediaType);

        // 3. GET cancel-preview must NOT cancel the appointment
        var previewResponse = await _client.GetAsync($"/api/appointments/cancel-preview?token={Uri.EscapeDataString(rawToken!)}");
        Assert.Equal(HttpStatusCode.OK, previewResponse.StatusCode);
        using var previewJson = JsonDocument.Parse(await previewResponse.Content.ReadAsStringAsync());
        Assert.Equal("Confirmed", previewJson.RootElement.GetProperty("status").GetString());
        Assert.True(previewJson.RootElement.GetProperty("canCancel").GetBoolean());
        Assert.False(previewJson.RootElement.TryGetProperty("clientEmail", out _));

        // 4. POST cancel must cancel and free the slot immediately
        var cancelResponse = await _client.PostAsJsonAsync("/api/appointments/cancel", new { token = rawToken });
        Assert.Equal(HttpStatusCode.OK, cancelResponse.StatusCode);
        using var cancelJson = JsonDocument.Parse(await cancelResponse.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", cancelJson.RootElement.GetProperty("status").GetString());
        Assert.NotNull(_factory.EmailSender.LastCancelled);
        Assert.Equal(1, _factory.EmailSender.AdminNotifications.Count(n => n.Type == AdminNotificationType.AppointmentCancelled));

        // 5. Slot 10:00 is free again
        var availabilityAfter = await _client.GetAsync($"/api/availability?serviceId={ActiveServiceId}&date={OpenMonday:yyyy-MM-dd}");
        using var afterJson = JsonDocument.Parse(await availabilityAfter.Content.ReadAsStringAsync());
        var freeTimes = afterJson.RootElement.EnumerateArray()
            .Select(e => e.GetProperty("localStartTime").GetString())
            .ToList();
        Assert.Contains("10:00", freeTimes);

        // 6. Second cancel returns 400 Bad Request ProblemDetails
        var secondCancel = await _client.PostAsJsonAsync("/api/appointments/cancel", new { token = rawToken });
        Assert.Equal(HttpStatusCode.BadRequest, secondCancel.StatusCode);
        Assert.Equal("application/problem+json", secondCancel.Content.Headers.ContentType?.MediaType);

        // 7. Unknown token returns 404 Not Found ProblemDetails
        var unknownToken = await _client.GetAsync("/api/appointments/cancel-preview?token=does-not-exist");
        Assert.Equal(HttpStatusCode.NotFound, unknownToken.StatusCode);
        Assert.Equal("application/problem+json", unknownToken.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task CreateAppointment_ConcurrentRequestsForSameSlot_OnlyOneSucceeds()
    {
        var startAtUtc = SalonTimeZone.ToUtc(OpenMonday, new TimeOnly(12, 0));

        var request1 = _client.PostAsJsonAsync("/api/appointments", new
        {
            serviceId = ActiveServiceId,
            startAtUtc,
            clientFullName = "Klijent Jedan",
            clientPhone = "0601112223",
            clientEmail = "one@example.com"
        });

        var request2 = _client.PostAsJsonAsync("/api/appointments", new
        {
            serviceId = ActiveServiceId,
            startAtUtc,
            clientFullName = "Klijent Dva",
            clientPhone = "0611112224",
            clientEmail = "two@example.com"
        });

        var responses = await Task.WhenAll(request1, request2);
        var statuses = responses.Select(r => r.StatusCode).OrderBy(s => s).ToList();

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], statuses);
    }

    [Fact]
    public async Task CreateAppointment_InvalidPayload_Returns400ProblemDetails()
    {
        var response = await _client.PostAsJsonAsync("/api/appointments", new
        {
            serviceId = ActiveServiceId,
            startAtUtc = SalonTimeZone.ToUtc(OpenMonday, new TimeOnly(11, 0)),
            clientFullName = "A",
            clientPhone = "011999888",
            clientEmail = "bad-email"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = json.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("ClientFullName", out _));
        Assert.True(errors.TryGetProperty("ClientPhone", out _));
        Assert.True(errors.TryGetProperty("ClientEmail", out _));
    }

    [Fact]
    public async Task AdminEndpoints_RequireLogin_AndCanManageServicesAndAvailabilityBlocks()
    {
        var unauthorized = await _client.GetAsync("/api/admin/services");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);

        await LoginAsAdminAsync();

        var serviceResponse = await _client.PostAsJsonAsync("/api/admin/services", new
        {
            name = "Dodatni tretman",
            description = "Opis usluge",
            durationMinutes = 45,
            bufferMinutes = 10,
            priceRsd = 2500,
            displayOrder = 3,
            isActive = false
        });
        Assert.Equal(HttpStatusCode.Created, serviceResponse.StatusCode);
        using var createdService = JsonDocument.Parse(await serviceResponse.Content.ReadAsStringAsync());
        var serviceId = createdService.RootElement.GetProperty("id").GetGuid();

        var activeServicesBeforeToggle = await _client.GetFromJsonAsync<JsonElement[]>("/api/services");
        Assert.Single(activeServicesBeforeToggle!);
        var activateResponse = await _client.PatchAsJsonAsync(
            $"/api/admin/services/{serviceId}/active",
            new { isActive = true });
        Assert.Equal(HttpStatusCode.OK, activateResponse.StatusCode);
        var activeServicesAfterToggle = await _client.GetFromJsonAsync<JsonElement[]>("/api/services");
        Assert.Equal(2, activeServicesAfterToggle!.Length);

        var deactivateResponse = await _client.PatchAsJsonAsync(
            $"/api/admin/services/{serviceId}/active",
            new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, deactivateResponse.StatusCode);

        var blockDate = new DateOnly(2027, 3, 8);
        var blockResponse = await _client.PostAsJsonAsync("/api/admin/availability-blocks", new
        {
            date = blockDate,
            startTime = (TimeOnly?)null,
            endTime = (TimeOnly?)null,
            reason = "Godišnji odmor"
        });
        Assert.Equal(HttpStatusCode.Created, blockResponse.StatusCode);
        using var createdBlock = JsonDocument.Parse(await blockResponse.Content.ReadAsStringAsync());
        var blockId = createdBlock.RootElement.GetProperty("id").GetGuid();

        var blockedSlots = await _client.GetFromJsonAsync<JsonElement[]>(
            $"/api/availability?serviceId={ActiveServiceId}&date={blockDate:yyyy-MM-dd}");
        Assert.Empty(blockedSlots!);

        var deleteBlockResponse = await _client.DeleteAsync($"/api/admin/availability-blocks/{blockId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteBlockResponse.StatusCode);
        var slotsAfterUnblock = await _client.GetFromJsonAsync<JsonElement[]>(
            $"/api/availability?serviceId={ActiveServiceId}&date={blockDate:yyyy-MM-dd}");
        Assert.NotEmpty(slotsAfterUnblock!);
    }

    [Fact]
    public async Task AdminCancellation_FreesThePublicBookingSlot()
    {
        await LoginAsAdminAsync();
        var date = new DateOnly(2027, 3, 1);
        var startAtUtc = SalonTimeZone.ToUtc(date, new TimeOnly(10, 0));
        var createResponse = await _client.PostAsJsonAsync("/api/appointments", new
        {
            serviceId = ActiveServiceId,
            startAtUtc,
            clientFullName = "Klijent Admin testa",
            clientPhone = "0601234567",
            clientEmail = "admin-test@example.com"
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var createdAppointment = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var appointmentId = createdAppointment.RootElement.GetProperty("id").GetGuid();

        var updateResponse = await _client.PatchAsJsonAsync(
            $"/api/admin/appointments/{appointmentId}/status",
            new { status = "Cancelled", internalComment = "Otkazano na zahtev klijentkinje" });
        Assert.Equal(HttpStatusCode.OK, updateResponse.StatusCode);

        using var updatedAppointment = JsonDocument.Parse(await updateResponse.Content.ReadAsStringAsync());
        Assert.Equal("Cancelled", updatedAppointment.RootElement.GetProperty("status").GetString());
        Assert.Equal(
            "Otkazano na zahtev klijentkinje",
            updatedAppointment.RootElement.GetProperty("internalComment").GetString());

        var availableSlots = await _client.GetFromJsonAsync<JsonElement[]>(
            $"/api/availability?serviceId={ActiveServiceId}&date={date:yyyy-MM-dd}");
        Assert.Contains(
            availableSlots!,
            slot => slot.GetProperty("localStartTime").GetString() == "10:00");
    }

    [Fact]
    public async Task AdminAvailabilityWindows_CanBulkCreateRejectOverlapAndDelete()
    {
        var unauthorized = await _client.GetAsync(
            "/api/admin/availability-windows?from=2027-04-05&to=2027-04-11");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        await LoginAsAdminAsync();

        var createResponse = await _client.PostAsJsonAsync("/api/admin/availability-windows", new
        {
            startTime = new TimeOnly(10, 0),
            endTime = new TimeOnly(15, 0),
            note = "Prolećni raspored",
            fromDate = new DateOnly(2027, 4, 5),
            toDate = new DateOnly(2027, 4, 11),
            daysOfWeek = new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Friday }
        });
        Assert.Equal(HttpStatusCode.Created, createResponse.StatusCode);
        using var createdJson = JsonDocument.Parse(await createResponse.Content.ReadAsStringAsync());
        var createdWindows = createdJson.RootElement.EnumerateArray().ToArray();
        Assert.Equal(3, createdWindows.Length);
        var firstWindowId = createdWindows[0].GetProperty("id").GetGuid();

        var list = await _client.GetFromJsonAsync<JsonElement[]>(
            "/api/admin/availability-windows?from=2027-04-05&to=2027-04-11");
        Assert.Equal(3, list!.Length);

        var overlapResponse = await _client.PostAsJsonAsync("/api/admin/availability-windows", new
        {
            startTime = new TimeOnly(14, 0),
            endTime = new TimeOnly(16, 0),
            note = (string?)null,
            dates = new[] { new DateOnly(2027, 4, 5) }
        });
        Assert.Equal(HttpStatusCode.Conflict, overlapResponse.StatusCode);
        Assert.Equal("application/problem+json", overlapResponse.Content.Headers.ContentType?.MediaType);

        var deleteResponse = await _client.DeleteAsync($"/api/admin/availability-windows/{firstWindowId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
    }

    private async Task LoginAsAdminAsync()
    {
        var response = await _client.PostAsJsonAsync("/api/admin/auth/login", new
        {
            username = "owner@example.test",
            password = "integration-test-password"
        });
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        var sessionResponse = await _client.GetAsync("/api/admin/auth/me");
        Assert.True(
            sessionResponse.StatusCode == HttpStatusCode.OK,
            $"Admin session returned {(int)sessionResponse.StatusCode}: {await sessionResponse.Content.ReadAsStringAsync()}");
    }

    public sealed class BookingTestFactory : WebApplicationFactory<Program>
    {
        public FakeEmailSender EmailSender { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=chani_test;Username=test;Password=test");
            builder.UseSetting("Database:SeedOnStartup", "false");
            builder.UseSetting("Admin:Username", "owner@example.test");
            builder.UseSetting("Admin:Password", "integration-test-password");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<ChaniLashesDbContext>>();
                services.RemoveAll<DbContextOptions<ChaniLashesDbContext>>();
                services.RemoveAll<ChaniLashesDbContext>();
                services.RemoveAll<TimeProvider>();
                services.RemoveAll<IEmailSender>();

                var dbName = $"ChaniLashesBookingTest_{Guid.NewGuid():N}";
                services.AddDbContext<ChaniLashesDbContext>(options =>
                    options.UseInMemoryDatabase(dbName));

                // Fixed time: 2027-02-01 06:00 Belgrade (05:00Z)
                services.AddSingleton<TimeProvider>(
                    new FixedTimeProvider(new DateTimeOffset(2027, 2, 1, 5, 0, 0, TimeSpan.Zero)));
                services.AddSingleton<IEmailSender>(EmailSender);
            });
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            var host = base.CreateHost(builder);

            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ChaniLashesDbContext>();

            db.Services.AddRange(
                Service.Create("Spray Tan", "spray-tan", "Ten", 30, 15, 3500, isActive: true, id: ActiveServiceId),
                Service.Create("Old Service", "old-service", "Inactive", 30, 15, 2000, isActive: false, id: InactiveServiceId));

            db.WorkingHours.AddRange(
                WorkingHours.Create(DayOfWeek.Monday, new TimeOnly(9, 0), new TimeOnly(18, 0)),
                WorkingHours.Closed(DayOfWeek.Sunday));

            db.AvailabilityWindows.AddRange(
                AvailabilityWindow.Create(OpenMonday, new TimeOnly(9, 0), new TimeOnly(18, 0)),
                AvailabilityWindow.Create(new DateOnly(2027, 3, 1), new TimeOnly(9, 0), new TimeOnly(18, 0)),
                AvailabilityWindow.Create(new DateOnly(2027, 3, 8), new TimeOnly(9, 0), new TimeOnly(18, 0)));

            db.TimeOffExceptions.Add(TimeOffException.Create(
                SalonTimeZone.ToUtc(OpenMonday, new TimeOnly(15, 0)),
                SalonTimeZone.ToUtc(OpenMonday, new TimeOnly(16, 0)),
                "Pauza"));

            db.SaveChanges();

            return host;
        }
    }

    public sealed class FakeEmailSender : IEmailSender
    {
        public BookingConfirmationEmail? LastConfirmation { get; private set; }
        public BookingCancelledEmail? LastCancelled { get; private set; }
        public List<BookingReminderEmail> Reminders { get; } = [];
        public List<AdminAppointmentNotificationEmail> AdminNotifications { get; } = [];

        public void Reset()
        {
            LastConfirmation = null;
            LastCancelled = null;
            Reminders.Clear();
            AdminNotifications.Clear();
        }

        public Task SendBookingConfirmationAsync(
            BookingConfirmationEmail email,
            CancellationToken cancellationToken = default)
        {
            LastConfirmation = email;
            return Task.CompletedTask;
        }

        public Task SendBookingCancelledAsync(
            BookingCancelledEmail email,
            CancellationToken cancellationToken = default)
        {
            LastCancelled = email;
            return Task.CompletedTask;
        }

        public Task SendReminderAsync(
            BookingReminderEmail email,
            CancellationToken cancellationToken = default)
        {
            Reminders.Add(email);
            return Task.CompletedTask;
        }

        public Task SendAdminNotificationAsync(
            AdminAppointmentNotificationEmail email,
            CancellationToken cancellationToken = default)
        {
            AdminNotifications.Add(email);
            return Task.CompletedTask;
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}

[CollectionDefinition(IntegrationTestCollection.Name, DisableParallelization = true)]
public sealed class IntegrationTestCollection
{
    public const string Name = "ApiIntegration";
}
