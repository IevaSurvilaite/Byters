using System.Net.Mail;
using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace LinkSpace.Api.Auth;

public static class AuthEndpoints
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/v1/auth").WithTags("Authentication");

        auth.MapPost("/register", async Task<Results<
            Accepted<RegistrationResponse>,
            Conflict<ProblemDetails>,
            ValidationProblem,
            ProblemHttpResult>> (
                RegisterRequest request,
                IAuthService service,
                ILogger<AuthService> logger,
                CancellationToken cancellationToken) =>
            {
                var validation = ValidateRegistration(request);
                if (validation is not null)
                {
                    return TypedResults.ValidationProblem(validation);
                }

                bool registered;
                try
                {
                    registered = await service.RegisterAsync(request, cancellationToken);
                }
                catch (SmtpException exception)
                {
                    logger.LogError(exception, "Failed to send a verification email during registration.");
                    return VerificationEmailDeliveryProblem();
                }

                if (!registered)
                {
                    return TypedResults.Conflict(new ProblemDetails
                    {
                        Status = StatusCodes.Status409Conflict,
                        Title = "El. pašto adresas jau registruotas",
                        Detail = "Paskyra su šiuo el. pašto adresu jau egzistuoja."
                    });
                }

                return TypedResults.Accepted(
                    (string?)null,
                    new RegistrationResponse(
                        "Paskyra sukurta. Patvirtinkite el. pašto adresą, naudodamiesi į el. paštą atsiųstą nuoroda."));
            })
            .WithName("Register")
            .WithSummary("Register an account and send an email verification link")
            .WithDescription("Email addresses are case-insensitively unique. Registration requires email verification before sign-in.")
            .Produces<RegistrationResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        auth.MapPost("/login", async Task<Results<
            Ok<LoginResponse>,
            ProblemHttpResult,
            ValidationProblem>> (
                LoginRequest request,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                if (!EmailAddressValidator.IsValid(request.Email))
                {
                    return TypedResults.ValidationProblem(InvalidEmailProblem());
                }

                var result = await service.LoginAsync(request, cancellationToken);
                return result.Status switch
                {
                    LoginStatus.Success => TypedResults.Ok(result.Response!),
                    LoginStatus.InvalidCredentials => TypedResults.Problem(
                        title: "Neteisingi prisijungimo duomenys",
                        detail: "El. pašto adresas arba slaptažodis neteisingas.",
                        statusCode: StatusCodes.Status401Unauthorized),
                    LoginStatus.EmailNotVerified => TypedResults.Problem(
                        title: "El. pašto adresas nepatvirtintas",
                        detail: "Prieš prisijungdami patvirtinkite el. pašto adresą. Galite paprašyti išsiųsti naują patvirtinimo nuorodą.",
                        statusCode: StatusCodes.Status403Forbidden,
                        extensions: new Dictionary<string, object?>
                        {
                            ["canResendVerificationEmail"] = true
                        }),
                    _ => throw new InvalidOperationException("Unknown login result.")
                };
            })
            .WithName("Login")
            .WithSummary("Sign in with a verified email address")
            .WithDescription("Returns a revocable bearer session token. Unverified accounts are not allowed to sign in.")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        auth.MapGet("/verify-email", async Task<Results<
            Ok<LoginResponse>,
            BadRequest<ProblemDetails>>> (
                string? token,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                var loginResponse = await service.ConfirmEmailAsync(
                    token ?? string.Empty,
                    cancellationToken);
                if (loginResponse is null)
                {
                    return TypedResults.BadRequest(new ProblemDetails
                    {
                        Status = StatusCodes.Status400BadRequest,
                        Title = "Patvirtinimo nuoroda netinkama",
                        Detail = "Nuoroda netinkama, jos galiojimo laikas baigėsi arba ji jau panaudota. Paprašykite naujos nuorodos."
                    });
                }

                return TypedResults.Ok(loginResponse);
            })
            .WithName("VerifyEmail")
            .WithSummary("Verify an email address and sign the user in")
            .WithDescription("Verification links expire after 24 hours and can be used only once. A session is created upon successful verification.")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest);

        auth.MapPost("/resend-verification", async Task<Results<
            Accepted<RegistrationResponse>,
            ValidationProblem,
            ProblemHttpResult>> (
                ResendVerificationRequest request,
                IAuthService service,
                ILogger<AuthService> logger,
                CancellationToken cancellationToken) =>
            {
                if (!EmailAddressValidator.IsValid(request.Email))
                {
                    return TypedResults.ValidationProblem(InvalidEmailProblem());
                }

                try
                {
                    await service.RequestVerificationEmailAsync(request.Email, cancellationToken);
                }
                catch (SmtpException exception)
                {
                    logger.LogError(exception, "Failed to resend a verification email.");
                    return VerificationEmailDeliveryProblem();
                }

                return TypedResults.Accepted(
                    (string?)null,
                    new RegistrationResponse(
                        "Jei paskyra yra ir gali gauti laišką, patvirtinimo nuoroda bus išsiųsta."));
            })
            .WithName("ResendVerificationEmail")
            .WithSummary("Request another email verification link")
            .WithDescription("Requests are limited to one every 60 seconds and five in 24 hours by default. The response does not reveal whether the account exists.")
            .Produces<RegistrationResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        auth.MapPost("/logout", async Task<NoContent> (
                ClaimsPrincipal principal,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                var sessionId = Guid.Parse(principal.FindFirstValue("session_id")!);
                await service.RevokeSessionAsync(sessionId, cancellationToken);
                return TypedResults.NoContent();
            })
            .RequireAuthorization()
            .WithName("Logout")
            .WithSummary("Revoke the current bearer session")
            .WithDescription("The current bearer token becomes invalid immediately.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static Dictionary<string, string[]>? ValidateRegistration(RegisterRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        if (!EmailAddressValidator.IsValid(request.Email))
        {
            errors["email"] = ["Įveskite galiojantį el. pašto adresą: vieną @ simbolį, taškinį domeną ir jokių tarpų."];
        }

        if (request.DisplayName.Trim().Length is < 2 or > 50)
        {
            errors["displayName"] = ["Rodomas vardas turi būti nuo 2 iki 50 simbolių."];
        }

        return errors.Count == 0 ? null : errors;
    }

    private static Dictionary<string, string[]> InvalidEmailProblem() =>
        new()
        {
            ["email"] = ["Įveskite galiojantį el. pašto adresą: vieną @ simbolį, taškinį domeną ir jokių tarpų."]
        };

    private static ProblemHttpResult VerificationEmailDeliveryProblem() =>
        TypedResults.Problem(
            title: "Nepavyko išsiųsti patvirtinimo laiško",
            detail: "Paskyra liko nepatvirtinta, nes patvirtinimo laiško išsiųsti nepavyko. Patikrinkite el. pašto nustatymus ir bandykite išsiųsti laišką dar kartą vėliau.",
            statusCode: StatusCodes.Status503ServiceUnavailable,
            extensions: new Dictionary<string, object?>
            {
                ["canResendVerificationEmail"] = true
            });
}
