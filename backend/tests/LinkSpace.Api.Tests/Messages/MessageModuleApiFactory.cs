using LinkSpace.Api;
using LinkSpace.Api.Messaging;
using LinkSpace.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LinkSpace.Api.Tests.Messages;

public sealed class MessageModuleApiFactory : IAsyncLifetime
{
    public const long CurrentUserId = 42;
    private WebApplication _app = null!;

    public HttpClient Client { get; private set; } = null!;
    internal FakeMessageService MessageService => _app.Services.GetRequiredService<FakeMessageService>();
    internal RecordingMessageEventPublisher EventPublisher =>
        _app.Services.GetRequiredService<RecordingMessageEventPublisher>();

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddSingleton<FakeMessageService>();
        builder.Services.AddSingleton<IMessageService>(provider =>
            provider.GetRequiredService<FakeMessageService>());
        builder.Services.AddSingleton<RecordingMessageEventPublisher>();
        builder.Services.AddSingleton<IMessageEventPublisher>(provider =>
            provider.GetRequiredService<RecordingMessageEventPublisher>());
        builder.Services.AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = TestAuthenticationHandler.SchemeName;
            options.DefaultChallengeScheme = TestAuthenticationHandler.SchemeName;
            options.DefaultScheme = TestAuthenticationHandler.SchemeName;
        }).AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
            TestAuthenticationHandler.SchemeName,
            _ => { });
        builder.Services.AddAuthorization();

        _app = builder.Build();
        _app.UseExceptionHandler();
        _app.UseStatusCodePages();
        _app.UseAuthentication();
        _app.UseAuthorization();
        _app.MapMessageEndpoints();
        await _app.StartAsync();
        Client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }

    public static HttpRequestMessage AuthenticatedRequest(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-Test-User", CurrentUserId.ToString());
        request.Headers.Add("X-Test-Session", Guid.NewGuid().ToString());
        return request;
    }
}
