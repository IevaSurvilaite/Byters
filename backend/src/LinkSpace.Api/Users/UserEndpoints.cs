using System.Security.Claims;
using LinkSpace.Api.Auth;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LinkSpace.Api.Users;

public static class UserEndpoints
{
    public static WebApplication MapUserEndpoints(this WebApplication app)
    {
        var users = app.MapGroup("/api/v1/users").WithTags("Users");

        users.MapGet("/me", async Task<Results<Ok<AuthenticatedUserResponse>, NotFound>> (
                ClaimsPrincipal principal,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                var userId = long.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)!);
                var user = await service.GetUserAsync(userId, cancellationToken);
                return user is null ? TypedResults.NotFound() : TypedResults.Ok(user);
            })
            .RequireAuthorization()
            .WithName("GetCurrentUser")
            .WithSummary("Get the signed-in user's profile")
            .WithDescription("Returns the profile for the user associated with the current bearer session.")
            .Produces<AuthenticatedUserResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound);

        return app;
    }
}
