using System.Security.Claims;
using LinkSpace.Api.Conversations;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;

namespace LinkSpace.Api.Messaging;

public static class MessageEndpoints
{
    public static WebApplication MapMessageEndpoints(this WebApplication app)
    {
        var conversations = app.MapGroup(MessageConstants.Routes.Conversations)
            .WithTags(MessageConstants.OpenApi.Tag)
            .RequireAuthorization();
        conversations.MapGet(MessageConstants.Routes.ConversationMessages, ListDirectMessagesAsync)
            .WithName(MessageConstants.OpenApi.ListDirectName)
            .WithSummary(MessageConstants.OpenApi.ListDirectSummary)
            .Produces<MessagePageResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);
        conversations.MapPost(MessageConstants.Routes.ConversationMessages, SendDirectMessageAsync)
            .WithName(MessageConstants.OpenApi.SendDirectName)
            .WithSummary(MessageConstants.OpenApi.SendDirectSummary)
            .Accepts<SendMessageForm>("multipart/form-data")
            .Produces<MessageResponse>(StatusCodes.Status200OK)
            .Produces<MessageResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ApiErrorResponse>(StatusCodes.Status413PayloadTooLarge)
            .Produces<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType);

        var channels = app.MapGroup(MessageConstants.Routes.Channels)
            .WithTags(MessageConstants.OpenApi.Tag)
            .RequireAuthorization();
        channels.MapGet(MessageConstants.Routes.ChannelMessages, ListChannelMessagesAsync)
            .WithName(MessageConstants.OpenApi.ListChannelName)
            .WithSummary(MessageConstants.OpenApi.ListChannelSummary)
            .Produces<MessagePageResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);
        channels.MapPost(MessageConstants.Routes.ChannelMessages, SendChannelMessageAsync)
            .WithName(MessageConstants.OpenApi.SendChannelName)
            .WithSummary(MessageConstants.OpenApi.SendChannelSummary)
            .Accepts<SendMessageForm>("multipart/form-data")
            .Produces<MessageResponse>(StatusCodes.Status200OK)
            .Produces<MessageResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ApiErrorResponse>(StatusCodes.Status413PayloadTooLarge)
            .Produces<ApiErrorResponse>(StatusCodes.Status415UnsupportedMediaType);

        var files = app.MapGroup("/api/v1/files")
            .WithTags("Files")
            .RequireAuthorization();
        files.MapGet(MessageConstants.Routes.AttachmentDownload, DownloadAttachmentAsync)
            .WithName(MessageConstants.OpenApi.DownloadAttachmentName)
            .WithSummary(MessageConstants.OpenApi.DownloadAttachmentSummary)
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        var messages = app.MapGroup(MessageConstants.Routes.Messages)
            .WithTags(MessageConstants.OpenApi.Tag)
            .RequireAuthorization();
        messages.MapPatch(MessageConstants.Routes.MessageById, EditMessageAsync)
            .WithName(MessageConstants.OpenApi.EditName)
            .WithSummary(MessageConstants.OpenApi.EditSummary)
            .Produces<MessageResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict);
        messages.MapDelete(MessageConstants.Routes.MessageById, DeleteMessageAsync)
            .WithName(MessageConstants.OpenApi.DeleteName)
            .WithSummary(MessageConstants.OpenApi.DeleteSummary)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        return app;
    }

    private static Task<IResult> ListDirectMessagesAsync(
        long conversationId,
        [FromQuery(Name = MessageConstants.Fields.BeforeSequence)] string? beforeSequence,
        [FromQuery(Name = MessageConstants.Fields.AfterSequence)] string? afterSequence,
        [FromQuery(Name = MessageConstants.Fields.Limit)] string? limit,
        ClaimsPrincipal principal,
        IMessageService service,
        CancellationToken cancellationToken) =>
        ListMessagesAsync(
            principal,
            service,
            MessageTarget.Direct(conversationId),
            beforeSequence,
            afterSequence,
            limit,
            cancellationToken);

    private static Task<IResult> ListChannelMessagesAsync(
        long channelId,
        [FromQuery(Name = MessageConstants.Fields.BeforeSequence)] string? beforeSequence,
        [FromQuery(Name = MessageConstants.Fields.AfterSequence)] string? afterSequence,
        [FromQuery(Name = MessageConstants.Fields.Limit)] string? limit,
        ClaimsPrincipal principal,
        IMessageService service,
        CancellationToken cancellationToken) =>
        ListMessagesAsync(
            principal,
            service,
            MessageTarget.Channel(channelId),
            beforeSequence,
            afterSequence,
            limit,
            cancellationToken);

    private static async Task<IResult> ListMessagesAsync(
        ClaimsPrincipal principal,
        IMessageService service,
        MessageTarget target,
        string? beforeSequence,
        string? afterSequence,
        string? limit,
        CancellationToken cancellationToken)
    {
        if (target.Id <= 0)
        {
            return ValidationError(
                target.ConversationId is not null
                    ? MessageConstants.Fields.ConversationId
                    : MessageConstants.Fields.ChannelId,
                MessageConstants.Messages.InvalidRequest);
        }

        if (beforeSequence is not null && afterSequence is not null)
        {
            return ValidationError(
                MessageConstants.Fields.BeforeSequence,
                MessageConstants.Messages.InvalidCursor);
        }

        long? before = null;
        if (beforeSequence is not null &&
            (!long.TryParse(beforeSequence, out var parsedBefore) || parsedBefore < 1))
        {
            return ValidationError(
                MessageConstants.Fields.BeforeSequence,
                MessageConstants.Messages.InvalidCursor);
        }
        else if (beforeSequence is not null)
        {
            before = long.Parse(beforeSequence);
        }

        long? after = null;
        if (afterSequence is not null &&
            (!long.TryParse(afterSequence, out var parsedAfter) || parsedAfter < 0))
        {
            return ValidationError(
                MessageConstants.Fields.AfterSequence,
                MessageConstants.Messages.InvalidCursor);
        }
        else if (afterSequence is not null)
        {
            after = long.Parse(afterSequence);
        }

        if (limit is not null &&
            (!int.TryParse(limit, out var parsedLimit) ||
             parsedLimit is < MessageConstants.PageSizeMin or > MessageConstants.PageSizeMax))
        {
            return ValidationError(MessageConstants.Fields.Limit, MessageConstants.Messages.InvalidLimit);
        }

        var pageSize = limit is null ? MessageConstants.PageSizeDefault : int.Parse(limit);
        try
        {
            var page = await service.ListAsync(
                CurrentUserId(principal), target, before, after, pageSize, cancellationToken);
            return TypedResults.Ok(page);
        }
        catch (MessageException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static Task<IResult> SendDirectMessageAsync(
        long conversationId,
        HttpRequest request,
        ClaimsPrincipal principal,
        IMessageService service,
        IMessageEventPublisher events,
        CancellationToken cancellationToken) =>
        SendMessageAsync(
            request, principal, service, events, MessageTarget.Direct(conversationId), cancellationToken);

    private static Task<IResult> SendChannelMessageAsync(
        long channelId,
        HttpRequest request,
        ClaimsPrincipal principal,
        IMessageService service,
        IMessageEventPublisher events,
        CancellationToken cancellationToken) =>
        SendMessageAsync(
            request, principal, service, events, MessageTarget.Channel(channelId), cancellationToken);

    private static async Task<IResult> SendMessageAsync(
        HttpRequest request,
        ClaimsPrincipal principal,
        IMessageService service,
        IMessageEventPublisher events,
        MessageTarget target,
        CancellationToken cancellationToken)
    {
        if (target.Id <= 0)
        {
            return ValidationError(
                target.ConversationId is not null
                    ? MessageConstants.Fields.ConversationId
                    : MessageConstants.Fields.ChannelId,
                MessageConstants.Messages.InvalidRequest);
        }

        try
        {
            await service.EnsureCanSendAsync(CurrentUserId(principal), target, cancellationToken);
        }
        catch (MessageException exception)
        {
            return ToErrorResult(exception);
        }

        if (!request.HasFormContentType)
        {
            return ValidationError(
                MessageConstants.Fields.ClientMessageId,
                MessageConstants.Messages.InvalidRequest);
        }

        var maxRequestBodySize = request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>();
        if (maxRequestBodySize is { IsReadOnly: false })
        {
            maxRequestBodySize.MaxRequestBodySize =
                MessageConstants.MaxAttachmentSizeBytes + 64 * 1024;
        }

        IFormCollection form;
        try
        {
            form = await request.ReadFormAsync(cancellationToken);
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return Error(
                MessageConstants.ErrorCodes.FileTooLarge,
                MessageConstants.Messages.AttachmentTooLarge,
                StatusCodes.Status413PayloadTooLarge);
        }
        catch (InvalidDataException)
        {
            return ValidationError(
                MessageConstants.Fields.File,
                MessageConstants.Messages.InvalidRequest);
        }

        if (form.Files.Count > 1 || form.Files.Any(file => file.Name != MessageConstants.Fields.File))
        {
            return ValidationError(
                MessageConstants.Fields.File,
                MessageConstants.Messages.TooManyAttachments);
        }

        if (!Guid.TryParse(form[MessageConstants.Fields.ClientMessageId], out var clientMessageId) ||
            clientMessageId == Guid.Empty)
        {
            return ValidationError(
                MessageConstants.Fields.ClientMessageId,
                MessageConstants.Messages.InvalidClientMessageId);
        }

        var content = form[MessageConstants.Fields.Content].ToString();
        var attachment = form.Files.SingleOrDefault();
        try
        {
            var result = await service.SendAsync(
                CurrentUserId(principal), target, clientMessageId, content, attachment, cancellationToken);
            if (result.WasChanged)
            {
                await events.MessageCreatedAsync(result.Message, result.RecipientIds, cancellationToken);
                return TypedResults.Created(
                    $"{MessageConstants.Routes.Messages}/{result.Message.Id}",
                    result.Message);
            }

            return TypedResults.Ok(result.Message);
        }
        catch (MessageException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<IResult> DownloadAttachmentAsync(
        long attachmentId,
        ClaimsPrincipal principal,
        IMessageService service,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (attachmentId <= 0)
        {
            return Error(ApiErrorCodes.NotFound, MessageConstants.Messages.MessageNotFound, StatusCodes.Status404NotFound);
        }

        try
        {
            var file = await service.DownloadAttachmentAsync(
                CurrentUserId(principal), attachmentId, cancellationToken);
            context.Response.Headers.XContentTypeOptions = "nosniff";
            context.Response.Headers.CacheControl = "private, no-store";
            return TypedResults.File(file.Content, file.ContentType, file.FileName);
        }
        catch (MessageException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<IResult> EditMessageAsync(
        long messageId,
        EditMessageRequest request,
        ClaimsPrincipal principal,
        IMessageService service,
        IMessageEventPublisher events,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.EditAsync(
                CurrentUserId(principal), messageId, request.Content, cancellationToken);
            await events.MessageUpdatedAsync(result.Message, result.RecipientIds, cancellationToken);
            return TypedResults.Ok(result.Message);
        }
        catch (MessageException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<IResult> DeleteMessageAsync(
        long messageId,
        ClaimsPrincipal principal,
        IMessageService service,
        IMessageEventPublisher events,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await service.DeleteAsync(
                CurrentUserId(principal), messageId, cancellationToken);
            if (result.WasChanged)
            {
                await events.MessageDeletedAsync(result.Message, result.RecipientIds, cancellationToken);
            }

            return TypedResults.NoContent();
        }
        catch (MessageException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static IResult ToErrorResult(MessageException exception) => exception switch
    {
        MessageValidationException validation => ValidationError(validation.Field, validation.Message),
        MessageNotFoundException => Error(ApiErrorCodes.NotFound, exception.Message, StatusCodes.Status404NotFound),
        MessageForbiddenException forbidden => Error(
            forbidden.ErrorCode, forbidden.Message, StatusCodes.Status403Forbidden),
        MessageDeletedException => Error(
            MessageConstants.ErrorCodes.MessageDeleted,
            exception.Message,
            StatusCodes.Status409Conflict),
        ClientMessageIdConflictException => Error(
            MessageConstants.ErrorCodes.ClientMessageIdConflict,
            exception.Message,
            StatusCodes.Status409Conflict),
        AttachmentTooLargeException => Error(
            MessageConstants.ErrorCodes.FileTooLarge,
            exception.Message,
            StatusCodes.Status413PayloadTooLarge),
        UnsupportedAttachmentTypeException => Error(
            MessageConstants.ErrorCodes.UnsupportedFileType,
            exception.Message,
            StatusCodes.Status415UnsupportedMediaType),
        _ => throw new InvalidOperationException(exception.Message, exception)
    };

    private static long CurrentUserId(ClaimsPrincipal principal) =>
        long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private static JsonHttpResult<ApiErrorResponse> ValidationError(string field, string message) =>
        TypedResults.Json(
            new ApiErrorResponse(
                ApiErrorCodes.ValidationError,
                MessageConstants.Messages.InvalidRequest,
                new Dictionary<string, string> { [field] = message }),
            statusCode: StatusCodes.Status400BadRequest);

    private static JsonHttpResult<ApiErrorResponse> Error(string code, string message, int statusCode) =>
        TypedResults.Json(new ApiErrorResponse(code, message), statusCode: statusCode);
}
