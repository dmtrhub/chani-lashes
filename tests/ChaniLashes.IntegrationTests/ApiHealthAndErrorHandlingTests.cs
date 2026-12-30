using System.Net;
using System.Text.Json;
using ChaniLashes.Api.Middleware;
using ChaniLashes.Domain.Exceptions;
using ChaniLashes.Infrastructure.Persistence;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;

namespace ChaniLashes.IntegrationTests;

[Collection(IntegrationTestCollection.Name)]
public sealed class ApiHealthAndErrorHandlingTests : IClassFixture<ApiHealthAndErrorHandlingTests.TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public ApiHealthAndErrorHandlingTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthLiveEndpoint_ReturnsOkWithHealthyJson()
    {
        var response = await _client.GetAsync("/health/live");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOkWithDatabaseCheck()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);

        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Healthy", json.RootElement.GetProperty("status").GetString());
        Assert.Equal("Healthy", json.RootElement.GetProperty("checks").GetProperty("database").GetProperty("status").GetString());
    }

    [Fact]
    public async Task GlobalExceptionHandler_MapsValidationExceptionTo400ProblemDetails()
    {
        var exception = new ValidationException([
            new ValidationFailure("ClientPhone", "Neispravan broj telefona.")
        ]);

        var (statusCode, contentType, json) = await InvokeHandlerAsync(exception);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Equal("application/problem+json", contentType);
        Assert.Equal("validation_error", json.RootElement.GetProperty("code").GetString());
        Assert.True(json.RootElement.GetProperty("errors").TryGetProperty("ClientPhone", out _));
        json.Dispose();
    }

    [Fact]
    public async Task GlobalExceptionHandler_MapsNotFoundExceptionTo404ProblemDetails()
    {
        var (statusCode, contentType, json) = await InvokeHandlerAsync(new NotFoundException("Usluga nije pronađena."));

        Assert.Equal(StatusCodes.Status404NotFound, statusCode);
        Assert.Equal("application/problem+json", contentType);
        Assert.Equal("resource_not_found", json.RootElement.GetProperty("code").GetString());
        Assert.Equal("Usluga nije pronađena.", json.RootElement.GetProperty("detail").GetString());
        json.Dispose();
    }

    [Fact]
    public async Task GlobalExceptionHandler_MapsConflictExceptionTo409ProblemDetails()
    {
        var (statusCode, contentType, json) = await InvokeHandlerAsync(new ConflictException("Termin je zauzet.", "slot_taken"));

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Equal("application/problem+json", contentType);
        Assert.Equal("slot_taken", json.RootElement.GetProperty("code").GetString());
        json.Dispose();
    }

    [Fact]
    public async Task GlobalExceptionHandler_MapsUnhandledExceptionTo500WithoutLeakingDetails()
    {
        var (statusCode, contentType, json) = await InvokeHandlerAsync(new InvalidOperationException("Sensitive SQL error"));

        Assert.Equal(StatusCodes.Status500InternalServerError, statusCode);
        Assert.Equal("application/problem+json", contentType);
        Assert.Equal("internal_server_error", json.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain("Sensitive SQL error", json.RootElement.GetProperty("detail").GetString());
        json.Dispose();
    }

    private async Task<(int StatusCode, string? ContentType, JsonDocument Json)> InvokeHandlerAsync(Exception exception)
    {
        using var scope = _factory.Services.CreateScope();
        var problemDetailsService = scope.ServiceProvider.GetRequiredService<IProblemDetailsService>();
        var handler = new GlobalExceptionHandler(problemDetailsService, NullLogger<GlobalExceptionHandler>.Instance);

        var httpContext = new DefaultHttpContext
        {
            RequestServices = scope.ServiceProvider
        };
        httpContext.Request.Method = HttpMethods.Post;
        httpContext.Request.Path = "/api/test";
        httpContext.Response.Body = new MemoryStream();

        var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);
        Assert.True(handled);

        httpContext.Response.Body.Position = 0;
        var json = await JsonDocument.ParseAsync(httpContext.Response.Body);
        var contentType = httpContext.Response.ContentType?.Split(';')[0];

        return (httpContext.Response.StatusCode, contentType, json);
    }

    public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:DefaultConnection", "Host=localhost;Database=chani_test;Username=test;Password=test");
            builder.UseSetting("Database:SeedOnStartup", "false");

            builder.ConfigureServices(services =>
            {
                services.RemoveAll<IDbContextOptionsConfiguration<ChaniLashesDbContext>>();
                services.RemoveAll<DbContextOptions<ChaniLashesDbContext>>();
                services.RemoveAll<ChaniLashesDbContext>();

                var dbName = $"ChaniLashesTest_{Guid.NewGuid():N}";
                services.AddDbContext<ChaniLashesDbContext>(options =>
                    options.UseInMemoryDatabase(dbName));
            });
        }
    }
}
