using System.Security.Claims;
using LinkSpace.Api;
using LinkSpace.Api.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LinkSpace.Api.Users;

public static class UserEndpoints
{
    public static WebApplication MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/v1/users").WithTags("Users");

        users.MapGet("/me", async Task<Results<
            Ok<AuthenticatedUserResponse>,
            NotFound<ApiErrorResponse>>> (
                ClaimsPrincipal principal,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                var userId = long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var user = await service.GetUserAsync(userId, cancellationToken);
                return user is null
                    ? TypedResults.NotFound(new ApiErrorResponse(
                        ApiErrorCodes.NotFound,
                        "Vartotojas nerastas."))
                    : TypedResults.Ok(user);
            })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithSummary("Get the signed-in user's profile")
            .WithDescription("Returns the profile for the user associated with the current bearer session.")
            .Produces<AuthenticatedUserResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status404NotFound);

        return app;
    }
}
