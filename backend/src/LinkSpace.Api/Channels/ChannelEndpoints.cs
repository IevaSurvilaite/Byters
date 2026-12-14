using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using static LinkSpace.Api.Channels.ChannelConstants;

namespace LinkSpace.Api.Channels;

/// <summary>
/// Controller layer: reads the request, validates parameters, calls the service
/// and turns the result or error into an HTTP response. No business logic here.
/// </summary>
public static class ChannelEndpoints
{
    public static WebApplication MapChannelEndpoints(this WebApplication app)
    {
        var channels = app.MapGroup(Routes.Channels)
            .WithTags(OpenApi.Tag)
            .RequireAuthorization();

        channels.MapGet(Routes.Root, ListChannelsAsync)
            .WithName(OpenApi.ListName)
            .WithSummary(OpenApi.ListSummary)
            .Produces<ChannelPageResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized);

        channels.MapPost(Routes.Root, CreateChannelAsync)
            .WithName(OpenApi.CreateName)
            .WithSummary(OpenApi.CreateSummary)
            .Produces<ChannelResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict);

        channels.MapGet(Routes.ById, GetChannelAsync)
            .WithName(OpenApi.GetName)
            .WithSummary(OpenApi.GetSummary)
            .Produces<ChannelResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        channels.MapPost(Routes.Join, JoinChannelAsync)
            .WithName(OpenApi.JoinName)
            .WithSummary(OpenApi.JoinSummary)
            .Produces<ChannelMemberResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        channels.MapPost(Routes.Leave, LeaveChannelAsync)
            .WithName(OpenApi.LeaveName)
            .WithSummary(OpenApi.LeaveSummary)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict);

        channels.MapGet(Routes.Members, ListMembersAsync)
            .WithName(OpenApi.ListMembersName)
            .WithSummary(OpenApi.ListMembersSummary)
            .Produces<IReadOnlyList<ChannelMemberResponse>>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        channels.MapPost(Routes.Members, AddMemberAsync)
            .WithName(OpenApi.AddMemberName)
            .WithSummary(OpenApi.AddMemberSummary)
            .Produces<ChannelMemberResponse>(StatusCodes.Status200OK)
            .Produces<ChannelMemberResponse>(StatusCodes.Status201Created)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        channels.MapDelete(Routes.Member, RemoveMemberAsync)
            .WithName(OpenApi.RemoveMemberName)
            .WithSummary(OpenApi.RemoveMemberSummary)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict);

        channels.MapPut(Routes.Owner, TransferOwnershipAsync)
            .WithName(OpenApi.TransferOwnershipName)
            .WithSummary(OpenApi.TransferOwnershipSummary)
            .Produces<ChannelMemberResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        return app;
    }

    private static async Task<Results<Ok<ChannelPageResponse>, JsonHttpResult<ApiErrorResponse>>> ListChannelsAsync(
        int? limit,
        string? cursor,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        var pageSize = limit ?? PageSizeDefault;
        if (pageSize is < PageSizeMin or > PageSizeMax)
        {
            return ValidationError(Fields.Limit, Messages.InvalidLimit);
        }

        long? afterChannelId = null;
        if (cursor is not null)
        {
            if (!long.TryParse(cursor, out var parsedCursor) || parsedCursor <= 0)
            {
                return ValidationError(Fields.Cursor, Messages.InvalidCursor);
            }

            afterChannelId = parsedCursor;
        }

        var page = await service.ListChannelsAsync(
            CurrentUserId(principal), afterChannelId, pageSize, cancellationToken);
        return TypedResults.Ok(page);
    }

    private static async Task<Results<Created<ChannelResponse>, JsonHttpResult<ApiErrorResponse>>> CreateChannelAsync(
        CreateChannelRequest request,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        var nameLength = request.Name?.Trim().Length ?? 0;
        if (nameLength is < NameMinLength or > NameMaxLength)
        {
            return ValidationError(Fields.Name, Messages.InvalidName);
        }

        if (request.Description?.Trim().Length > DescriptionMaxLength)
        {
            return ValidationError(Fields.Description, Messages.DescriptionTooLong);
        }

        try
        {
            var channel = await service.CreateChannelAsync(CurrentUserId(principal), request, cancellationToken);
            return TypedResults.Created($"{Routes.Channels}/{channel.Id}", channel);
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<Ok<ChannelResponse>, JsonHttpResult<ApiErrorResponse>>> GetChannelAsync(
        long channelId,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        try
        {
            return TypedResults.Ok(
                await service.GetChannelAsync(CurrentUserId(principal), channelId, cancellationToken));
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<Ok<ChannelMemberResponse>, JsonHttpResult<ApiErrorResponse>>> JoinChannelAsync(
        long channelId,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        try
        {
            return TypedResults.Ok(
                await service.JoinChannelAsync(CurrentUserId(principal), channelId, cancellationToken));
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<NoContent, JsonHttpResult<ApiErrorResponse>>> LeaveChannelAsync(
        long channelId,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        try
        {
            await service.LeaveChannelAsync(CurrentUserId(principal), channelId, cancellationToken);
            return TypedResults.NoContent();
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<Ok<IReadOnlyList<ChannelMemberResponse>>, JsonHttpResult<ApiErrorResponse>>> ListMembersAsync(
        long channelId,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        try
        {
            return TypedResults.Ok(
                await service.ListMembersAsync(CurrentUserId(principal), channelId, cancellationToken));
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<
        Ok<ChannelMemberResponse>,
        Created<ChannelMemberResponse>,
        JsonHttpResult<ApiErrorResponse>>> AddMemberAsync(
            long channelId,
            AddChannelMemberRequest request,
            ClaimsPrincipal principal,
            IChannelService service,
            CancellationToken cancellationToken)
    {
        if (request.UserId <= 0)
        {
            return ValidationError(Fields.UserId, Messages.InvalidUserId);
        }

        try
        {
            var result = await service.AddMemberAsync(
                CurrentUserId(principal), channelId, request.UserId, cancellationToken);
            return result.WasCreated
                ? TypedResults.Created($"{Routes.Channels}/{channelId}/members/{request.UserId}", result.Member)
                : TypedResults.Ok(result.Member);
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<NoContent, JsonHttpResult<ApiErrorResponse>>> RemoveMemberAsync(
        long channelId,
        long userId,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        try
        {
            await service.RemoveMemberAsync(CurrentUserId(principal), channelId, userId, cancellationToken);
            return TypedResults.NoContent();
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static async Task<Results<Ok<ChannelMemberResponse>, JsonHttpResult<ApiErrorResponse>>> TransferOwnershipAsync(
        long channelId,
        TransferOwnershipRequest request,
        ClaimsPrincipal principal,
        IChannelService service,
        CancellationToken cancellationToken)
    {
        if (request.UserId <= 0)
        {
            return ValidationError(Fields.UserId, Messages.InvalidUserId);
        }

        try
        {
            return TypedResults.Ok(await service.TransferOwnershipAsync(
                CurrentUserId(principal), channelId, request.UserId, cancellationToken));
        }
        catch (ChannelException exception)
        {
            return ToErrorResult(exception);
        }
    }

    private static long CurrentUserId(ClaimsPrincipal principal) =>
        long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);

    /// <summary>Turns a business error from the service into the HTTP status and error code from the API contract.</summary>
    private static JsonHttpResult<ApiErrorResponse> ToErrorResult(ChannelException exception) => exception switch
    {
        ChannelValidationException validation => ValidationError(validation.Field, validation.Message),
        ChannelNotFoundException => Error(ApiErrorCodes.NotFound, exception.Message, StatusCodes.Status404NotFound),
        NotAChannelMemberException => Error(ErrorCodes.NotAMember, exception.Message, StatusCodes.Status403Forbidden),
        NotChannelOwnerException => Error(ErrorCodes.Forbidden, exception.Message, StatusCodes.Status403Forbidden),
        ChannelNameTakenException => Error(ErrorCodes.ChannelNameTaken, exception.Message, StatusCodes.Status409Conflict),
        OwnerMustTransferException => Error(ErrorCodes.OwnerMustTransfer, exception.Message, StatusCodes.Status409Conflict),
        _ => throw new InvalidOperationException(exception.Message, exception)
    };

    private static JsonHttpResult<ApiErrorResponse> ValidationError(string field, string message) =>
        TypedResults.Json(
            new ApiErrorResponse(
                ApiErrorCodes.ValidationError,
                Messages.InvalidRequest,
                new Dictionary<string, string> { [field] = message }),
            statusCode: StatusCodes.Status400BadRequest);

    private static JsonHttpResult<ApiErrorResponse> Error(string code, string message, int statusCode) =>
        TypedResults.Json(new ApiErrorResponse(code, message), statusCode: statusCode);
}
