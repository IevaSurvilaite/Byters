using System.Net;
using LinkSpace.Api.Tests.Conversations;

namespace LinkSpace.Api.Tests.Accounts;

public sealed class AccountEndpointTests(ConversationModuleApiFactory factory)
    : IClassFixture<ConversationModuleApiFactory>
{
    private const string MeUrl = "/api/v1/users/me";

    private readonly HttpClient _client = factory.Client;
    private readonly FakeAccountService _service = ResetService(factory);

    [Fact]
    public async Task Delete_RequiresAuthentication()
    {
        var response = await _client.DeleteAsync(MeUrl);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.Calls);
    }

    [Fact]
    public async Task Delete_DeletesSignedInUserAndReturnsNoContent()
    {
        using var request = ConversationModuleApiFactory.AuthenticatedRequest(HttpMethod.Delete, MeUrl);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(ConversationModuleApiFactory.CurrentUserId, _service.DeletedUserId);
    }

    private static FakeAccountService ResetService(ConversationModuleApiFactory factory)
    {
        factory.AccountService.Reset();
        return factory.AccountService;
    }
}
