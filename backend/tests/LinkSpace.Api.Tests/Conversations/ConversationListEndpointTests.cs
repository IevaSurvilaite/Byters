using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Messaging;

namespace LinkSpace.Api.Tests.Conversations;

public sealed class ConversationListEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string ConversationsUrl = "/api/v1/conversations";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeConversationService _service = ResetService(factory);

    [Fact]
    public async Task List_RequiresAuthentication()
    {
        var response = await _client.GetAsync(ConversationsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Theory]
    [InlineData("?limit=0", ConversationConstants.JsonFields.Limit)]
    [InlineData("?limit=101", ConversationConstants.JsonFields.Limit)]
    [InlineData("?cursor=abc", ConversationConstants.JsonFields.Cursor)]
    [InlineData("?cursor=-1", ConversationConstants.JsonFields.Cursor)]
    public async Task List_RejectsInvalidPagingParameters(string query, string field)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, ConversationsUrl + query);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.ValidationError, error?.Error);
        Assert.True(error?.Details?.ContainsKey(field));
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task List_UsesDefaultsAndReturnsBothItemTypesWithContractFields()
    {
        _service.PageResult = new ConversationPageResponse(
            [
                new DirectConversationResponse(10, new PublicUserResponse(3, "Bob"), DateTimeOffset.UtcNow),
                new ChannelConversationResponse(10, "Bendras", DateTimeOffset.UtcNow)
            ],
            "2");
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, ConversationsUrl);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(0, _service.RequestedOffset);
        Assert.Equal(ConversationConstants.PageSizeDefault, _service.RequestedPageSize);
        Assert.Equal(ConversationModuleApiFactory.CurrentUserId, _service.RequestedCurrentUserId);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("2", json.RootElement.GetProperty("next_cursor").GetString());
        var items = json.RootElement.GetProperty("items");
        Assert.Equal("direct", items[0].GetProperty("type").GetString());
        Assert.Equal(10, items[0].GetProperty("id").GetInt64());
        Assert.Equal("channel", items[1].GetProperty("type").GetString());
        Assert.Equal(10, items[1].GetProperty("channel_id").GetInt64());
        Assert.Equal("Bendras", items[1].GetProperty("title").GetString());
        Assert.Equal(JsonValueKind.Null, items[1].GetProperty("last_message").ValueKind);
    }

    [Fact]
    public async Task List_ReturnsLastMessageInMessageFormat()
    {
        var lastMessage = new MessageResponse(
            5, new PublicUserResponse(3, "Bob"), 10, null, Guid.NewGuid(), 3, "Labas",
            IsEdited: false, IsDeleted: false, DateTimeOffset.UtcNow, EditedAt: null, DeletedAt: null);
        _service.PageResult = new ConversationPageResponse(
            [new DirectConversationResponse(10, new PublicUserResponse(3, "Bob"), DateTimeOffset.UtcNow) { LastMessage = lastMessage }],
            null);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, ConversationsUrl);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var message = json.RootElement.GetProperty("items")[0].GetProperty("last_message");
        Assert.Equal("Labas", message.GetProperty("content").GetString());
        Assert.Equal(3, message.GetProperty("seq").GetInt64());
        Assert.Equal("Bob", message.GetProperty("sender").GetProperty("display_name").GetString());
        Assert.False(message.GetProperty("is_deleted").GetBoolean());
    }

    [Fact]
    public async Task List_PassesCursorAndLimitToService()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Get, ConversationsUrl + "?limit=20&cursor=40");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(40, _service.RequestedOffset);
        Assert.Equal(20, _service.RequestedPageSize);
    }

    private static FakeConversationService ResetService(ConversationModuleApiFactory factory)
    {
        factory.ConversationService.Reset();
        factory.ChannelService.Reset();
        return factory.ConversationService;
    }
}
