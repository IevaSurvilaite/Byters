using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using static LinkSpace.Api.Accounts.AccountConstants;

namespace LinkSpace.Api.Accounts;

/// <summary>Controller layer for account deletion. No business logic here.</summary>
public static class AccountEndpoints
{
    public static WebApplication MapAccountEndpoints(this WebApplication app)
    {
        app.MapGroup(Routes.Users)
            .WithTags(OpenApi.Tag)
            .RequireAuthorization()
            .MapDelete(Routes.Me, DeleteCurrentUserAsync)
            .WithName(OpenApi.DeleteName)
            .WithSummary(OpenApi.DeleteSummary)
            .Produces(StatusCodes.Status204NoContent)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static async Task<NoContent> DeleteCurrentUserAsync(
        ClaimsPrincipal principal,
        IAccountService service,
        CancellationToken cancellationToken)
    {
        var currentUserId = long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await service.DeleteAccountAsync(currentUserId, cancellationToken);
        return TypedResults.NoContent();
    }
}
