using System.Net.Http.Json;
using LinkSpace.Api;
using LinkSpace.Api.Accounts;
using LinkSpace.Api.Channels;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Tests.Accounts;
using LinkSpace.Api.Tests.Channels;
using LinkSpace.Api.Tests.Infrastructure;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace LinkSpace.Api.Tests.Conversations;

/// <summary>
/// Test host with only the conversations, channels and account deletion endpoints.
/// Services are replaced by fakes, so endpoint tests check HTTP behaviour only (black-box).
/// </summary>
public sealed class ConversationModuleApiFactory : IAsyncLifetime
{
    public const long CurrentUserId = 42;

    private WebApplication _app = null!;

    public HttpClient Client { get; private set; } = null!;
    public FakeConversationService ConversationService => _app.Services.GetRequiredService<FakeConversationService>();
    public FakeChannelService ChannelService => _app.Services.GetRequiredService<FakeChannelService>();
    public FakeAccountService AccountService => _app.Services.GetRequiredService<FakeAccountService>();

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddProblemDetails();
        builder.Services.AddSingleton<FakeConversationService>();
        builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
        builder.Services.AddSingleton<IConversationService>(provider =>
            provider.GetRequiredService<FakeConversationService>());
        builder.Services.AddSingleton<FakeChannelService>();
        builder.Services.AddSingleton<IChannelService>(provider =>
            provider.GetRequiredService<FakeChannelService>());
        builder.Services.AddSingleton<FakeAccountService>();
        builder.Services.AddSingleton<IAccountService>(provider =>
            provider.GetRequiredService<FakeAccountService>());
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
        _app.MapConversationEndpoints();
        _app.MapChannelEndpoints();
        _app.MapAccountEndpoints();
        await _app.StartAsync();
        Client = _app.GetTestClient();
    }

    public async Task DisposeAsync()
    {
        Client.Dispose();
        await _app.DisposeAsync();
    }

    /// <summary>Creates a request signed in as <see cref="CurrentUserId"/>.</summary>
    public static HttpRequestMessage AuthenticatedRequest(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("X-Test-User", CurrentUserId.ToString());
        request.Headers.Add("X-Test-Session", Guid.NewGuid().ToString());
        if (body is not null)
        {
            request.Content = JsonContent.Create(body);
        }

        return request;
    }
}
