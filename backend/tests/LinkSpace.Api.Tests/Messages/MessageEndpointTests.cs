using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LinkSpace.Api;
using LinkSpace.Api.Messaging;

namespace LinkSpace.Api.Tests.Messages;

public sealed class MessageEndpointTests(MessageModuleApiFactory factory)
    : IClassFixture<MessageModuleApiFactory>
{
    private readonly HttpClient _client = factory.Client;
    private readonly FakeMessageService _service = ResetService(factory);
    private readonly RecordingMessageEventPublisher _events = factory.EventPublisher;

    private static FakeMessageService ResetService(MessageModuleApiFactory factory)
    {
        factory.EventPublisher.Events.Clear();
        factory.MessageService.Reset();
        return factory.MessageService;
    }

    [Fact]
    public async Task ListMessages_RequiresAuthentication()
    {
        var response = await _client.GetAsync("/api/v1/conversations/10/messages");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task SendMessage_ReturnsCreatedAndPublishesOnlyForNewMessages()
    {
        using var request = CreateSendRequest("/api/v1/conversations/10/messages");

        var created = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        Assert.Equal(MessageTarget.Direct(10), _service.RequestedTarget);
        Assert.Equal(MessageModuleApiFactory.CurrentUserId, _service.RequestedUserId);
        Assert.Equal("hello", _service.RequestedContent);
        using var responseJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
        Assert.Equal(15, responseJson.RootElement.GetProperty("id").GetInt64());
        Assert.Equal(3, responseJson.RootElement.GetProperty("seq").GetInt64());
        Assert.Equal("Alice", responseJson.RootElement.GetProperty("sender")
            .GetProperty("display_name").GetString());
        Assert.Equal(MessageConstants.Events.Created, Assert.Single(_events.Events).Name);
        Assert.Equal([MessageModuleApiFactory.CurrentUserId, 17], _events.Events[0].Recipients);

        _events.Events.Clear();
        _service.SendResult = _service.SendResult with { WasChanged = false };
        using var retry = CreateSendRequest("/api/v1/conversations/10/messages");

        var retried = await _client.SendAsync(retry);

        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
        Assert.Empty(_events.Events);
    }

    [Fact]
    public async Task ListMessages_RejectsBothCursorsWithValidationError()
    {
        using var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Get, "/api/v1/channels/3/messages?before_seq=4&after_seq=5");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.Equal(ApiErrorCodes.ValidationError, error?.Error);
    }

    [Fact]
    public async Task DeleteMessage_ReturnsNoContentAndPublishesDeletedMessage()
    {
        using var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Delete, "/api/v1/messages/15");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var published = Assert.Single(_events.Events);
        Assert.Equal(MessageConstants.Events.Deleted, published.Name);
        Assert.True(published.Message.IsDeleted);
        Assert.Null(published.Message.Content);
    }

    [Fact]
    public async Task EditMessage_ReturnsUpdatedMessageAndPublishesUpdate()
    {
        using var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Patch, "/api/v1/messages/15");
        request.Content = JsonContent.Create(new { content = "edited" });

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(MessageConstants.Events.Updated, Assert.Single(_events.Events).Name);
        Assert.True(_events.Events[0].Message.IsEdited);
    }

    [Fact]
    public async Task SendMessage_AcceptsAnAttachmentWithoutText()
    {
        using var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, "/api/v1/channels/3/messages");
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(Guid.NewGuid().ToString()), "client_message_id");
        using var file = new ByteArrayContent([0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        content.Add(file, "file", "attachment.bin");
        request.Content = content;

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(_service.ReceivedAttachment);
        Assert.Equal(string.Empty, _service.RequestedContent);
        Assert.Equal(MessageConstants.Events.Created, Assert.Single(_events.Events).Name);
    }

    [Fact]
    public async Task SendMessage_RejectsMoreThanOneAttachment()
    {
        using var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, "/api/v1/channels/3/messages");
        using var content = new MultipartFormDataContent();
        content.Add(new StringContent(Guid.NewGuid().ToString()), "client_message_id");
        content.Add(new ByteArrayContent([1]), "file", "one.txt");
        content.Add(new ByteArrayContent([2]), "file", "two.txt");
        request.Content = content;

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, _service.SendCalls);
        Assert.Empty(_events.Events);
    }

    [Fact]
    public async Task SendMessage_MapsAttachmentValidationFailuresToDocumentedStatusCodes()
    {
        using var tooLargeRequest = CreateAttachmentRequest();
        _service.SendException = new AttachmentTooLargeException();

        var tooLargeResponse = await _client.SendAsync(tooLargeRequest);
        var tooLargeError = await tooLargeResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, tooLargeResponse.StatusCode);
        Assert.Equal(MessageConstants.ErrorCodes.FileTooLarge, tooLargeError?.Error);

        _service.SendException = new UnsupportedAttachmentTypeException();
        using var unsupportedRequest = CreateAttachmentRequest();

        var unsupportedResponse = await _client.SendAsync(unsupportedRequest);
        var unsupportedError = await unsupportedResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, unsupportedResponse.StatusCode);
        Assert.Equal(MessageConstants.ErrorCodes.UnsupportedFileType, unsupportedError?.Error);
    }

    [Fact]
    public async Task DownloadAttachment_ReturnsAnAuthorizedFileAsAnAttachment()
    {
        using var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Get, "/api/v1/files/17/download");

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("test file", await response.Content.ReadAsStringAsync());
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
    }

    private static HttpRequestMessage CreateSendRequest(string url)
    {
        var request = MessageModuleApiFactory.AuthenticatedRequest(HttpMethod.Post, url);
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(Guid.NewGuid().ToString()), "client_message_id");
        content.Add(new StringContent("hello"), "content");
        request.Content = content;
        return request;
    }

    private static HttpRequestMessage CreateAttachmentRequest()
    {
        var request = MessageModuleApiFactory.AuthenticatedRequest(
            HttpMethod.Post, "/api/v1/channels/3/messages");
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(Guid.NewGuid().ToString()), "client_message_id");
        content.Add(new ByteArrayContent([0x89, 0x50, 0x4E, 0x47]), "file", "file.png");
        request.Content = content;
        return request;
    }
}
