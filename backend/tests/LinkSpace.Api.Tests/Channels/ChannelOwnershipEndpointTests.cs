using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api.Channels;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Tests.Conversations;

namespace LinkSpace.Api.Tests.Channels;

public sealed class ChannelOwnershipEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string OwnerUrl = "/api/v1/channels/5/owner";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeChannelService _service = ResetService(factory);

    [Fact]
    public async Task Transfer_RequiresAuthentication()
    {
        var response = await _client.PutAsJsonAsync(OwnerUrl, new { user_id = 7 });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public async Task Transfer_RejectsInvalidUserId(long userId)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Put, OwnerUrl, new { user_id = userId });

        var response = await _client.SendAsync(request);

        var error = await AssertError(response, HttpStatusCode.BadRequest, ApiErrorCodes.ValidationError);
        Assert.True(error.Details?.ContainsKey(ChannelConstants.Fields.UserId));
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task Transfer_ReturnsNewOwnerMembership()
    {
        _service.MemberResult = new ChannelMemberResponse(
            new PublicUserResponse(7, "Alice"), ChannelConstants.Roles.Owner, DateTimeOffset.UtcNow);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Put, OwnerUrl, new { user_id = 7 });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(5, _service.RequestedChannelId);
        Assert.Equal(7, _service.RequestedMemberUserId);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(ChannelConstants.Roles.Owner, json.RootElement.GetProperty("role").GetString());
        Assert.Equal(7, json.RootElement.GetProperty("user").GetProperty("id").GetInt64());
    }

    [Fact]
    public async Task Transfer_ReturnsValidationErrorWhenNewOwnerIsNotMember()
    {
        _service.ExceptionToThrow = new ChannelValidationException(
            ChannelConstants.Fields.UserId, ChannelConstants.Messages.NewOwnerMustBeMember);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Put, OwnerUrl, new { user_id = 7 });

        var response = await _client.SendAsync(request);

        var error = await AssertError(response, HttpStatusCode.BadRequest, ApiErrorCodes.ValidationError);
        Assert.True(error.Details?.ContainsKey(ChannelConstants.Fields.UserId));
    }

    [Fact]
    public async Task Transfer_ReturnsForbiddenForNonOwner()
    {
        _service.ExceptionToThrow = new NotChannelOwnerException(ChannelConstants.Messages.OnlyOwnerCanTransfer);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Put, OwnerUrl, new { user_id = 7 });

        var response = await _client.SendAsync(request);

        await AssertError(response, HttpStatusCode.Forbidden, ChannelConstants.ErrorCodes.Forbidden);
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
