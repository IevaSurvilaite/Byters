using System.Net;
using System.Net.Http.Json;
using LinkSpace.Api;
using LinkSpace.Api.Auth;
using LinkSpace.Api.Tests.Infrastructure;

namespace LinkSpace.Api.Tests;

public sealed class UserEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.Client;
    private readonly FakeAuthService _service = ResetService(factory);

    [Fact]
    public async Task GetCurrentUser_RequiresAuthentication()
    {
        var response = await _client.GetAsync("/api/v1/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.GetUserCalls);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsNotFoundWhenUserDoesNotExist()
    {
        using var request = AuthenticatedRequest();

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.NotFound, error?.Error);
    }

    [Fact]
    public async Task GetCurrentUser_ReturnsCurrentUser()
    {
        var user = new AuthenticatedUserResponse(
            42,
            "user@example.com",
            "Test User",
            DateTimeOffset.UtcNow);
        _service.UserResult = user;
        using var request = AuthenticatedRequest();

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var actual = await response.Content.ReadFromJsonAsync<AuthenticatedUserResponse>();
        Assert.Equal(user, actual);
        Assert.Equal(42, _service.RequestedUserId);
    }

    private static FakeAuthService ResetService(ApiFactory factory)
    {
        factory.AuthService.Reset();
        return factory.AuthService;
    }

    private static HttpRequestMessage AuthenticatedRequest()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/users/me");
        request.Headers.Add("X-Test-User", "42");
        request.Headers.Add("X-Test-Session", Guid.NewGuid().ToString());
        return request;
    }

}
