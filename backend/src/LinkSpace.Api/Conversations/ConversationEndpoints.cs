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

        return app;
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
