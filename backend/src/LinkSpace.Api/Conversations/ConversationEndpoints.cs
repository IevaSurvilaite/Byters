using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using static LinkSpace.Api.Conversations.ConversationConstants;

namespace LinkSpace.Api.Conversations;

/// <summary>
/// Controller layer: reads the request, validates parameters, calls the service
/// and turns the result or error into an HTTP response. No business logic here.
/// </summary>
public static class ConversationEndpoints
{
    public static WebApplication MapConversationEndpoints(this WebApplication app)
    {
        var conversations = app.MapGroup(Routes.Conversations)
            .WithTags(OpenApi.Tag)
            .RequireAuthorization();

        conversations.MapPost(Routes.Direct, CreateOrGetDirectConversationAsync)
            .WithName(OpenApi.CreateOrGetDirectName)
            .WithSummary(OpenApi.CreateOrGetDirectSummary)
            .Produces<DirectConversationResponse>(StatusCodes.Status200OK)
            .Produces<DirectConversationResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        conversations.MapGet(Routes.Root, ListConversationsAsync)
            .WithName(OpenApi.ListName)
            .WithSummary(OpenApi.ListSummary)
            .Produces<ConversationPageResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized);

        // FR-2.1: user search lives here because it is used to start a direct conversation.
        app.MapGroup(Routes.Users)
            .WithTags(OpenApi.UsersTag)
            .RequireAuthorization()
            .MapGet(Routes.Root, SearchUsersAsync)
            .WithName(OpenApi.SearchUsersName)
            .WithSummary(OpenApi.SearchUsersSummary)
            .Produces<UserPageResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<Results<Ok<UserPageResponse>, JsonHttpResult<ApiErrorResponse>>> SearchUsersAsync(
        string? query,
        int? limit,
        string? cursor,
        ClaimsPrincipal principal,
        IConversationService service,
        CancellationToken cancellationToken)
    {
        var trimmedLength = query?.Trim().Length ?? 0;
        if (trimmedLength is 0 or > SearchQueryMaxLength)
        {
            return ValidationError(JsonFields.Query, Messages.InvalidSearchQuery);
        }

        var pageSize = limit ?? PageSizeDefault;
        if (pageSize is < PageSizeMin or > PageSizeMax)
        {
            return ValidationError(JsonFields.Limit, Messages.InvalidLimit);
        }

        long? afterUserId = null;
        if (cursor is not null)
        {
            if (!long.TryParse(cursor, out var parsedCursor) || parsedCursor <= 0)
            {
                return ValidationError(JsonFields.Cursor, Messages.InvalidCursor);
            }

            afterUserId = parsedCursor;
        }

        var currentUserId = long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var page = await service.SearchUsersAsync(currentUserId, query!, afterUserId, pageSize, cancellationToken);
        return TypedResults.Ok(page);
    }

    private static async Task<Results<Ok<ConversationPageResponse>, JsonHttpResult<ApiErrorResponse>>> ListConversationsAsync(
        int? limit,
        string? cursor,
        ClaimsPrincipal principal,
        IConversationService service,
        CancellationToken cancellationToken)
    {
        var pageSize = limit ?? PageSizeDefault;
        if (pageSize is < PageSizeMin or > PageSizeMax)
        {
            return ValidationError(JsonFields.Limit, Messages.InvalidLimit);
        }

        var offset = 0;
        if (cursor is not null && (!int.TryParse(cursor, out offset) || offset < 0))
        {
            return ValidationError(JsonFields.Cursor, Messages.InvalidCursor);
        }

        var currentUserId = long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var page = await service.ListConversationsAsync(currentUserId, offset, pageSize, cancellationToken);
        return TypedResults.Ok(page);
    }

    private static async Task<Results<
        Ok<DirectConversationResponse>,
        Created<DirectConversationResponse>,
        JsonHttpResult<ApiErrorResponse>>> CreateOrGetDirectConversationAsync(
            CreateDirectConversationRequest request,
            ClaimsPrincipal principal,
            IConversationService service,
            CancellationToken cancellationToken)
    {
        if (request.UserId <= 0)
        {
            return ValidationError(JsonFields.UserId, Messages.InvalidUserId);
        }

        var currentUserId = long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try
        {
            var result = await service.CreateOrGetDirectConversationAsync(
                currentUserId, request.UserId, cancellationToken);
            var conversation = result.Conversation;
            return result.WasCreated
                ? TypedResults.Created(
                    $"{Routes.Conversations}/{conversation.Id}{Routes.MessagesSuffix}", conversation)
                : TypedResults.Ok(conversation);
        }
        catch (ConversationValidationException exception)
        {
            return ValidationError(exception.Field, exception.Message);
        }
        catch (ConversationUserNotFoundException exception)
        {
            return TypedResults.Json(
                new ApiErrorResponse(ApiErrorCodes.NotFound, exception.Message),
                statusCode: StatusCodes.Status404NotFound);
        }
    }

    private static JsonHttpResult<ApiErrorResponse> ValidationError(string field, string message) =>
        TypedResults.Json(
            new ApiErrorResponse(
                ApiErrorCodes.ValidationError,
                Messages.InvalidRequest,
                new Dictionary<string, string> { [field] = message }),
            statusCode: StatusCodes.Status400BadRequest);
}
