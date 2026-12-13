using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api.Conversations;

namespace LinkSpace.Api.Tests.Conversations;

public sealed class ConversationEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string DirectUrl = "/api/v1/conversations/direct";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeConversationService _service = ResetService(factory);

    [Fact]
    public async Task CreateDirect_RequiresAuthentication()
    {
        var response = await _client.PostAsJsonAsync(DirectUrl, new { user_id = 3 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task CreateDirect_RejectsInvalidUserId(long userId)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, DirectUrl, new { user_id = userId });

        var response = await _client.SendAsync(request);

        await AssertValidationError(response, ConversationConstants.JsonFields.UserId);
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task CreateDirect_ReturnsCreatedWithLocationForNewConversation()
    {
        _service.Result = new DirectConversationResult(SampleConversation(), WasCreated: true);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, DirectUrl, new { user_id = 3 });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/v1/conversations/10/messages", response.Headers.Location?.OriginalString);
        Assert.Equal(ConversationModuleApiFactory.CurrentUserId, _service.RequestedCurrentUserId);
        Assert.Equal(3, _service.RequestedOtherUserId);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var body = json.RootElement;
        Assert.Equal(10, body.GetProperty("id").GetInt64());
        Assert.Equal("direct", body.GetProperty("type").GetString());
        Assert.Equal("Bob", body.GetProperty("participant").GetProperty("display_name").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("last_message").ValueKind);
        Assert.True(body.TryGetProperty("created_at", out _));
    }

    [Fact]
    public async Task CreateDirect_ReturnsOkForExistingConversation()
    {
        _service.Result = new DirectConversationResult(SampleConversation(), WasCreated: false);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, DirectUrl, new { user_id = 3 });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task CreateDirect_ReturnsValidationErrorForConversationWithSelf()
    {
        _service.ExceptionToThrow = new ConversationValidationException(
            ConversationConstants.JsonFields.UserId,
            ConversationConstants.Messages.CannotStartConversationWithSelf);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, DirectUrl, new { user_id = ConversationModuleApiFactory.CurrentUserId });

        var response = await _client.SendAsync(request);

        await AssertValidationError(response, ConversationConstants.JsonFields.UserId);
    }

    [Fact]
    public async Task CreateDirect_ReturnsNotFoundForUnknownUser()
    {
        _service.ExceptionToThrow = new ConversationUserNotFoundException();
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, DirectUrl, new { user_id = 999 });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.NotFound, error?.Error);
    }

    private static DirectConversationResponse SampleConversation() =>
        new(10, new PublicUserResponse(3, "Bob"), DateTimeOffset.UtcNow);

    private static async Task AssertValidationError(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.ValidationError, error?.Error);
        Assert.True(error?.Details?.ContainsKey(field));
    }

    private static FakeConversationService ResetService(ConversationModuleApiFactory factory)
    {
        factory.ConversationService.Reset();
        factory.ChannelService.Reset();
        return factory.ConversationService;
    }
}
