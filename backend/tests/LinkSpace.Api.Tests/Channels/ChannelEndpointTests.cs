using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api.Channels;
using LinkSpace.Api.Tests.Conversations;

namespace LinkSpace.Api.Tests.Channels;

public sealed class ChannelEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string ChannelsUrl = "/api/v1/channels";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeChannelService _service = ResetService(factory);

    [Fact]
    public async Task List_RequiresAuthentication()
    {
        var response = await _client.GetAsync(ChannelsUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Theory]
    [InlineData("?limit=0", ChannelConstants.Fields.Limit)]
    [InlineData("?limit=101", ChannelConstants.Fields.Limit)]
    [InlineData("?cursor=abc", ChannelConstants.Fields.Cursor)]
    [InlineData("?cursor=-1", ChannelConstants.Fields.Cursor)]
    public async Task List_RejectsInvalidPagingParameters(string query, string field)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, ChannelsUrl + query);

        var response = await _client.SendAsync(request);

        var error = await AssertError(response, HttpStatusCode.BadRequest, ApiErrorCodes.ValidationError);
        Assert.True(error.Details?.ContainsKey(field));
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task List_UsesDefaultPageSizeAndReturnsContractFields()
    {
        _service.PageResult = new ChannelPageResponse([_service.ChannelResult], "5");
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, ChannelsUrl);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(ChannelConstants.PageSizeDefault, _service.RequestedPageSize);
        Assert.Null(_service.RequestedAfterChannelId);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("5", json.RootElement.GetProperty("next_cursor").GetString());
        var item = json.RootElement.GetProperty("items")[0];
        Assert.Equal(1, item.GetProperty("member_count").GetInt32());
        Assert.True(item.GetProperty("is_member").GetBoolean());
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    [InlineData("12345678901234567890123456789012345678901")]
    public async Task Create_RejectsInvalidName(string name)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, ChannelsUrl, new { name });

        var response = await _client.SendAsync(request);

        var error = await AssertError(response, HttpStatusCode.BadRequest, ApiErrorCodes.ValidationError);
        Assert.True(error.Details?.ContainsKey(ChannelConstants.Fields.Name));
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task Create_RejectsTooLongDescription()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, ChannelsUrl, new { name = "Bendras", description = new string('a', 501) });

        var response = await _client.SendAsync(request);

        var error = await AssertError(response, HttpStatusCode.BadRequest, ApiErrorCodes.ValidationError);
        Assert.True(error.Details?.ContainsKey(ChannelConstants.Fields.Description));
    }

    [Fact]
    public async Task Create_ReturnsCreatedWithLocation()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, ChannelsUrl, new { name = "Bendras" });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/v1/channels/5", response.Headers.Location?.OriginalString);
        Assert.Equal(ConversationModuleApiFactory.CurrentUserId, _service.RequestedUserId);
    }

    [Fact]
    public async Task Create_ReturnsConflictWhenNameIsTaken()
    {
        _service.ExceptionToThrow = new ChannelNameTakenException();
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, ChannelsUrl, new { name = "Bendras" });

        var response = await _client.SendAsync(request);

        await AssertError(response, HttpStatusCode.Conflict, ChannelConstants.ErrorCodes.ChannelNameTaken);
    }

    [Fact]
    public async Task Get_ReturnsNotFoundForUnknownChannel()
    {
        _service.ExceptionToThrow = new ChannelNotFoundException(ChannelConstants.Messages.ChannelNotFound);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, $"{ChannelsUrl}/999");

        var response = await _client.SendAsync(request);

        await AssertError(response, HttpStatusCode.NotFound, ApiErrorCodes.NotFound);
        Assert.Equal(999, _service.RequestedChannelId);
    }

    [Fact]
    public async Task Join_ReturnsMembership()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Post, $"{ChannelsUrl}/5/join");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(ChannelConstants.Roles.Member, json.RootElement.GetProperty("role").GetString());
        Assert.True(json.RootElement.TryGetProperty("joined_at", out _));
    }

    [Fact]
    public async Task Leave_ReturnsNoContent()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Post, $"{ChannelsUrl}/5/leave");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(5, _service.RequestedChannelId);
    }

    [Fact]
    public async Task Leave_ReturnsConflictForOwner()
    {
        _service.ExceptionToThrow = new OwnerMustTransferException();
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Post, $"{ChannelsUrl}/5/leave");

        var response = await _client.SendAsync(request);

        await AssertError(response, HttpStatusCode.Conflict, ChannelConstants.ErrorCodes.OwnerMustTransfer);
    }

    private static async Task<ApiErrorResponse> AssertError(
        HttpResponseMessage response, HttpStatusCode status, string errorCode)
    {
        Assert.Equal(status, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal(errorCode, error.Error);
        return error;
    }

    private static FakeChannelService ResetService(ConversationModuleApiFactory factory)
    {
        factory.ConversationService.Reset();
        factory.ChannelService.Reset();
        return factory.ChannelService;
    }
}
