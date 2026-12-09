using System.Net.Mail;
using System.Security.Claims;
using LinkSpace.Api;
using Microsoft.AspNetCore.Http.HttpResults;

namespace LinkSpace.Api.Auth;

public static class AuthEndpoints
{
    public static WebApplication MapAuthEndpoints(this WebApplication app)
    {
        var auth = app.MapGroup("/api/v1/auth").WithTags("Authentication");

        auth.MapPost("/register", async Task<Results<
            Accepted<RegistrationResponse>,
            JsonHttpResult<ApiErrorResponse>>> (
                RegisterRequest request,
                IAuthService service,
                ILogger<AuthService> logger,
                CancellationToken cancellationToken) =>
            {
                var validation = ValidateRegistration(request);
                if (validation is not null)
                {
                    return Error(
                        ApiErrorCodes.ValidationError,
                        "Pateikti duomenys neteisingi.",
                        StatusCodes.Status400BadRequest,
                        validation);
                }

                bool registered;
                try
                {
                    registered = await service.RegisterAsync(request, cancellationToken);
                }
                catch (SmtpException exception)
                {
                    logger.LogError(exception, "Failed to send a verification email during registration.");
                    return VerificationEmailDeliveryError();
                }

                if (!registered)
                {
                    return Error(
                        ApiErrorCodes.EmailTaken,
                        "Paskyra su šiuo el. pašto adresu jau egzistuoja.",
                        StatusCodes.Status409Conflict);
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
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status409Conflict)
            .Produces<ApiErrorResponse>(StatusCodes.Status503ServiceUnavailable);

        auth.MapPost("/login", async Task<Results<
            Ok<LoginResponse>,
            JsonHttpResult<ApiErrorResponse>>> (
                LoginRequest request,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                var validation = ValidateLogin(request);
                if (validation is not null)
                {
                    return Error(
                        ApiErrorCodes.ValidationError,
                        "Pateikti duomenys neteisingi.",
                        StatusCodes.Status400BadRequest,
                        validation);
                }

                var result = await service.LoginAsync(request, cancellationToken);
                return result.Status switch
                {
                    LoginStatus.Success => TypedResults.Ok(result.Response!),
                    LoginStatus.InvalidCredentials => Error(
                        ApiErrorCodes.InvalidCredentials,
                        "El. pašto adresas arba slaptažodis neteisingas.",
                        StatusCodes.Status401Unauthorized),
                    LoginStatus.EmailNotVerified => Error(
                        ApiErrorCodes.EmailNotVerified,
                        "Prieš prisijungdami patvirtinkite el. pašto adresą. Galite paprašyti išsiųsti naują patvirtinimo nuorodą.",
                        StatusCodes.Status403Forbidden),
                    _ => throw new InvalidOperationException("Unknown login result.")
                };
            })
            .WithName("Login")
            .WithSummary("Sign in with a verified email address")
            .WithDescription("Returns a revocable bearer session token. Unverified accounts are not allowed to sign in.")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized)
            .Produces<ApiErrorResponse>(StatusCodes.Status403Forbidden);

        auth.MapGet("/verify-email", async Task<Results<
            Ok<LoginResponse>,
            JsonHttpResult<ApiErrorResponse>>> (
                string? token,
                IAuthService service,
                CancellationToken cancellationToken) =>
            {
                var loginResponse = await service.ConfirmEmailAsync(
                    token ?? string.Empty,
                    cancellationToken);
                if (loginResponse is null)
                {
                    return Error(
                        ApiErrorCodes.InvalidVerificationToken,
                        "Nuoroda netinkama, jos galiojimo laikas baigėsi arba ji jau panaudota. Paprašykite naujos nuorodos.",
                        StatusCodes.Status400BadRequest);
                }

                return TypedResults.Ok(loginResponse);
            })
            .WithName("VerifyEmail")
            .WithSummary("Verify an email address and sign the user in")
            .WithDescription("Verification links expire after 24 hours and can be used only once. A session is created upon successful verification.")
            .Produces<LoginResponse>(StatusCodes.Status200OK)
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest);

        auth.MapPost("/resend-verification", async Task<Results<
            Accepted<RegistrationResponse>,
            JsonHttpResult<ApiErrorResponse>>> (
                ResendVerificationRequest request,
                IAuthService service,
                ILogger<AuthService> logger,
                CancellationToken cancellationToken) =>
            {
                var validation = ValidateResendVerification(request);
                if (validation is not null)
                {
                    return Error(
                        ApiErrorCodes.ValidationError,
                        "Pateikti duomenys neteisingi.",
                        StatusCodes.Status400BadRequest,
                        validation);
                }

                try
                {
                    await service.RequestVerificationEmailAsync(request.Email, cancellationToken);
                }
                catch (SmtpException exception)
                {
                    logger.LogError(exception, "Failed to resend a verification email.");
                    return VerificationEmailDeliveryError();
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
            .Produces<ApiErrorResponse>(StatusCodes.Status400BadRequest)
            .Produces<ApiErrorResponse>(StatusCodes.Status503ServiceUnavailable);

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
            .Produces<ApiErrorResponse>(StatusCodes.Status401Unauthorized);

        return app;
    }

    private static IReadOnlyDictionary<string, string>? ValidateRegistration(RegisterRequest request)
    {
        var errors = new Dictionary<string, string>();
        ValidateEmail(request.Email, errors);

        if (string.IsNullOrWhiteSpace(request.DisplayName) ||
            request.DisplayName.Length > 50 ||
            request.DisplayName.Trim().Length < 2)
        {
            errors["display_name"] = "Rodomas vardas turi būti nuo 2 iki 50 simbolių.";
        }

        ValidatePassword(request.Password, errors);
        return errors.Count == 0 ? null : errors;
    }

    private static IReadOnlyDictionary<string, string>? ValidateLogin(LoginRequest request)
    {
        var errors = new Dictionary<string, string>();
        ValidateEmail(request.Email, errors);
        ValidatePassword(request.Password, errors);
        return errors.Count == 0 ? null : errors;
    }

    private static IReadOnlyDictionary<string, string>? ValidateResendVerification(
        ResendVerificationRequest request)
    {
        var errors = new Dictionary<string, string>();
        ValidateEmail(request.Email, errors);
        return errors.Count == 0 ? null : errors;
    }

    private static void ValidateEmail(string? email, IDictionary<string, string> errors)
    {
        if (!EmailAddressValidator.IsValid(email))
        {
            errors["email"] =
                "Įveskite galiojantį el. pašto adresą: vieną @ simbolį, taškinį domeną ir jokių tarpų.";
        }
    }

    private static void ValidatePassword(string? password, IDictionary<string, string> errors)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            errors["password"] = "Slaptažodis turi būti bent 8 simbolių.";
        }
    }

    private static JsonHttpResult<ApiErrorResponse> VerificationEmailDeliveryError() =>
        Error(
            ApiErrorCodes.EmailDeliveryFailed,
            "Nepavyko išsiųsti patvirtinimo laiško. Patikrinkite el. pašto nustatymus ir bandykite dar kartą vėliau.",
            StatusCodes.Status503ServiceUnavailable);

    private static JsonHttpResult<ApiErrorResponse> Error(
        string code,
        string message,
        int statusCode,
        IReadOnlyDictionary<string, string>? details = null) =>
        TypedResults.Json(new ApiErrorResponse(code, message, details), statusCode: statusCode);
}
