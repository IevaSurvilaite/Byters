using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api.Channels;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Tests.Conversations;

namespace LinkSpace.Api.Tests.Channels;

public sealed class ChannelMemberEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string MembersUrl = "/api/v1/channels/5/members";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeChannelService _service = ResetService(factory);

    [Fact]
    public async Task ListMembers_RequiresAuthentication()
    {
        var response = await _client.GetAsync(MembersUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task ListMembers_ReturnsForbiddenForNonMember()
    {
        _service.ExceptionToThrow = new NotAChannelMemberException();
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, MembersUrl);

        var response = await _client.SendAsync(request);

        await AssertError(response, HttpStatusCode.Forbidden, ChannelConstants.ErrorCodes.NotAMember);
    }

    [Fact]
    public async Task ListMembers_ReturnsMembersWithContractFields()
    {
        _service.MembersResult =
        [
            new ChannelMemberResponse(new PublicUserResponse(1, "Owner"), ChannelConstants.Roles.Owner, DateTimeOffset.UtcNow)
        ];
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Get, MembersUrl);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var member = json.RootElement[0];
        Assert.Equal(ChannelConstants.Roles.Owner, member.GetProperty("role").GetString());
        Assert.Equal("Owner", member.GetProperty("user").GetProperty("display_name").GetString());
        Assert.True(member.TryGetProperty("joined_at", out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task AddMember_RejectsInvalidUserId(long userId)
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, MembersUrl, new { user_id = userId });

        var response = await _client.SendAsync(request);

        var error = await AssertError(response, HttpStatusCode.BadRequest, ApiErrorCodes.ValidationError);
        Assert.True(error.Details?.ContainsKey(ChannelConstants.Fields.UserId));
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task AddMember_ReturnsCreatedWithLocationForNewMember()
    {
        _service.MemberWasCreated = true;
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, MembersUrl, new { user_id = 7 });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("/api/v1/channels/5/members/7", response.Headers.Location?.OriginalString);
        Assert.Equal(5, _service.RequestedChannelId);
        Assert.Equal(7, _service.RequestedMemberUserId);
    }

    [Fact]
    public async Task AddMember_ReturnsOkForExistingMember()
    {
        _service.MemberWasCreated = false;
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, MembersUrl, new { user_id = 7 });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AddMember_ReturnsForbiddenForNonOwner()
    {
        _service.ExceptionToThrow = new NotChannelOwnerException(ChannelConstants.Messages.OnlyOwnerCanManageMembers);
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, MembersUrl, new { user_id = 7 });

        var response = await _client.SendAsync(request);

        await AssertError(response, HttpStatusCode.Forbidden, ChannelConstants.ErrorCodes.Forbidden);
    }

    [Fact]
    public async Task RemoveMember_ReturnsNoContent()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Delete, $"{MembersUrl}/7");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(5, _service.RequestedChannelId);
        Assert.Equal(7, _service.RequestedMemberUserId);
    }

    [Fact]
    public async Task RemoveMember_ReturnsConflictWhenOwnerRemovesThemselves()
    {
        _service.ExceptionToThrow = new OwnerMustTransferException();
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Delete, $"{MembersUrl}/{ConversationModuleApiFactory.CurrentUserId}");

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
