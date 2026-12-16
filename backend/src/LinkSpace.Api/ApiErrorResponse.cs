namespace LinkSpace.Api;

public sealed record ApiErrorResponse(
    string Error,
    string Message,
    IReadOnlyDictionary<string, string>? Details = null);

public static class ApiErrorCodes
{
    public const string ValidationError = "VALIDATION_ERROR";
    public const string EmailTaken = "EMAIL_TAKEN";
    public const string InvalidCredentials = "INVALID_CREDENTIALS";
    public const string EmailNotVerified = "EMAIL_NOT_VERIFIED";
    public const string InvalidVerificationToken = "INVALID_VERIFICATION_TOKEN";
    public const string EmailDeliveryFailed = "EMAIL_DELIVERY_FAILED";
    public const string Unauthorized = "UNAUTHORIZED";
    public const string NotFound = "NOT_FOUND";
    public const string Forbidden = "FORBIDDEN";
    public const string InternalServerError = "INTERNAL_SERVER_ERROR";
}

public static class ApiErrorMessages
{
    public const string InternalServerError = "Įvyko serverio klaida. Bandykite dar kartą vėliau.";
}
