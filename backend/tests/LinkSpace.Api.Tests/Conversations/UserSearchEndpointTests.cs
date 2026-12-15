using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api.Conversations;

namespace LinkSpace.Api.Tests.Conversations;

public sealed class UserSearchEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string UsersUrl = "/api/v1/users";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeConversationService _service = ResetService(factory);

    [Fact]
    public async Task Search_RequiresAuthentication()
    {
        var response = await _client.GetAsync(UsersUrl + "?query=bob");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Theory]
    [InlineData("", ConversationConstants.JsonFields.Query)]
    [InlineData("?query=", ConversationConstants.JsonFields.Query)]
    [InlineData("?query=%20%20", ConversationConstants.JsonFields.Query)]
    [InlineData("?query=bob&limit=0", ConversationConstants.JsonFields.Limit)]
    [InlineData("?query=bob&limit=101", ConversationConstants.JsonFields.Limit)]
    [InlineData("?query=bob&cursor=abc", ConversationConstants.JsonFields.Cursor)]
    public async Task Search_RejectsInvalidParameters(string queryString, string field)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, UsersUrl + queryString);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.ValidationError, error?.Error);
        Assert.True(error?.Details?.ContainsKey(field));
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task Search_RejectsTooLongQuery()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Get, UsersUrl + "?query=" + new string('a', 255));

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task Search_ReturnsUsersWithoutEmails()
    {
        _service.UserPageResult = new UserPageResponse([new PublicUserResponse(3, "Bob")], "3");
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, UsersUrl + "?query=bob");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("bob", _service.RequestedQuery);
        Assert.Equal(ConversationModuleApiFactory.CurrentUserId, _service.RequestedCurrentUserId);
        Assert.Equal(ConversationConstants.PageSizeDefault, _service.RequestedPageSize);
        Assert.Null(_service.RequestedAfterUserId);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("3", json.RootElement.GetProperty("next_cursor").GetString());
        var user = json.RootElement.GetProperty("items")[0];
        Assert.Equal(3, user.GetProperty("id").GetInt64());
        Assert.Equal("Bob", user.GetProperty("display_name").GetString());
        Assert.False(user.TryGetProperty("email", out _));
    }

    [Fact]
    public async Task Search_PassesCursorAndLimitToService()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Get, UsersUrl + "?query=bob&limit=10&cursor=7");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(10, _service.RequestedPageSize);
        Assert.Equal(7, _service.RequestedAfterUserId);
    }

    private static FakeConversationService ResetService(ConversationModuleApiFactory factory)
    {
        factory.ConversationService.Reset();
        factory.ChannelService.Reset();
        return factory.ConversationService;
    }
}
