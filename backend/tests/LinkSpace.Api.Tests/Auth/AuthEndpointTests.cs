using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using LinkSpace.Api;
using LinkSpace.Api.Auth;
using LinkSpace.Api.Tests.Infrastructure;

namespace LinkSpace.Api.Tests.Auth;

public sealed class AuthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client = factory.Client;
    private readonly FakeAuthService _service = ResetService(factory);

    [Fact]
    public async Task Register_RejectsInvalidEmailWithoutCallingService()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest
            {
                Email = "not-an-email",
                DisplayName = "Test User",
                Password = "password123"
            });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, _service.RegisterCalls);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.ValidationError, error.Error);
        Assert.Contains("email", error.Details!.Keys);
    }

    [Fact]
    public async Task Register_ValidatesMissingFieldsUsingCommonErrorResponse()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.ValidationError, error.Error);
        Assert.Contains("email", error.Details!.Keys);
        Assert.Contains("display_name", error.Details.Keys);
        Assert.Contains("password", error.Details.Keys);
    }

    [Fact]
    public async Task Register_ReturnsAcceptedForNewAccount()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest
            {
                Email = "user@example.com",
                DisplayName = "Test User",
                Password = "password123"
            });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(await response.Content.ReadFromJsonAsync<RegistrationResponse>());
        Assert.Equal(1, _service.RegisterCalls);
    }

    [Fact]
    public async Task Register_ReturnsConflictWhenEmailIsAlreadyRegistered()
    {
        _service.RegisterResult = false;

        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest
            {
                Email = "user@example.com",
                DisplayName = "Test User",
                Password = "password123"
            });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.EmailTaken, error.Error);
    }

    [Fact]
    public async Task Register_ReturnsServiceUnavailableWhenEmailCannotBeSent()
    {
        _service.RegisterException = new EmailDeliveryException("SMTP unavailable");

        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest
            {
                Email = "user@example.com",
                DisplayName = "Test User",
                Password = "password123"
            });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.EmailDeliveryFailed, error.Error);
    }

    [Fact]
    public async Task UnexpectedException_ReturnsInternalServerErrorWithoutDetails()
    {
        const string internalDetail = "database password leaked in exception text";
        _service.RegisterException = new InvalidOperationException(internalDetail);

        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/register",
            new RegisterRequest
            {
                Email = "user@example.com",
                DisplayName = "Test User",
                Password = "password123"
            });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(internalDetail, body);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.InternalServerError, error.Error);
        Assert.Equal(ApiErrorMessages.InternalServerError, error.Message);
    }

    [Theory]
    [InlineData(LoginStatus.InvalidCredentials, HttpStatusCode.Unauthorized)]
    [InlineData(LoginStatus.EmailNotVerified, HttpStatusCode.Forbidden)]
    public async Task Login_MapsFailureStatuses(LoginStatus status, HttpStatusCode expectedStatus)
    {
        _service.LoginResult = new LoginResult(status, null);

        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest { Email = "user@example.com", Password = "password123" });

        Assert.Equal(expectedStatus, response.StatusCode);
        Assert.Equal(1, _service.LoginCalls);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(
            status == LoginStatus.InvalidCredentials
                ? ApiErrorCodes.InvalidCredentials
                : ApiErrorCodes.EmailNotVerified,
            error.Error);
    }

    [Fact]
    public async Task Login_ReturnsBadRequestForInvalidEmailWithoutCallingService()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest { Email = "bad-email", Password = "password123" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, _service.LoginCalls);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.ValidationError, error.Error);
        Assert.Contains("email", error.Details!.Keys);
    }

    [Fact]
    public async Task Login_ReturnsSessionWhenCredentialsAreValid()
    {
        var login = CreateLoginResponse();
        _service.LoginResult = new LoginResult(LoginStatus.Success, login);

        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/login",
            new LoginRequest { Email = "user@example.com", Password = "password123" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(login, await response.Content.ReadFromJsonAsync<LoginResponse>());
    }

    [Fact]
    public async Task VerifyEmail_ReturnsBadRequestWhenTokenIsInvalid()
    {
        var response = await _client.GetAsync("/api/v1/auth/verify-email?token=bad");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(1, _service.ConfirmationCalls);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.InvalidVerificationToken, error.Error);
    }

    [Fact]
    public async Task VerifyEmail_ReturnsSessionWhenTokenIsValid()
    {
        var login = CreateLoginResponse();
        _service.ConfirmationResult = login;

        var response = await _client.GetAsync("/api/v1/auth/verify-email?token=valid");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(login, await response.Content.ReadFromJsonAsync<LoginResponse>());
    }

    [Fact]
    public async Task ResendVerification_RejectsInvalidEmailWithoutCallingService()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/resend-verification",
            new ResendVerificationRequest { Email = "bad-email" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, _service.VerificationEmailCalls);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.ValidationError, error.Error);
        Assert.Contains("email", error.Details!.Keys);
    }

    [Fact]
    public async Task ResendVerification_ReturnsAccepted()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/resend-verification",
            new ResendVerificationRequest { Email = "user@example.com" });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(1, _service.VerificationEmailCalls);
    }

    [Fact]
    public async Task ResendVerification_ReturnsServiceUnavailableWhenEmailCannotBeSent()
    {
        _service.VerificationEmailException = new EmailDeliveryException("SMTP unavailable");

        var response = await _client.PostAsJsonAsync(
            "/api/v1/auth/resend-verification",
            new ResendVerificationRequest { Email = "user@example.com" });

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var error = await ReadApiErrorAsync(response);
        Assert.Equal(ApiErrorCodes.EmailDeliveryFailed, error.Error);
    }

    [Fact]
    public async Task Logout_RequiresAuthentication()
    {
        var response = await _client.PostAsync("/api/v1/auth/logout", content: null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(0, _service.RevokeSessionCalls);
    }

    [Fact]
    public async Task Logout_RevokesTheAuthenticatedSession()
    {
        var sessionId = Guid.NewGuid();
        using var request = AuthenticatedRequest(HttpMethod.Post, "/api/v1/auth/logout", sessionId);

        var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(sessionId, _service.RevokedSessionId);
    }

    private static FakeAuthService ResetService(ApiFactory factory)
    {
        factory.AuthService.Reset();
        return factory.AuthService;
    }

    private static LoginResponse CreateLoginResponse() =>
        new(
            "test-token",
            "Bearer",
            new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero),
            new AuthenticatedUserResponse(
                42,
                "user@example.com",
                "Test User",
                new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero)));

    private static async Task<ApiErrorResponse> ReadApiErrorAsync(HttpResponseMessage response)
    {
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        return error;
    }

    private static HttpRequestMessage AuthenticatedRequest(
        HttpMethod method,
        string uri,
        Guid sessionId)
    {
        var request = new HttpRequestMessage(method, uri);
        request.Headers.Add("X-Test-User", "42");
        request.Headers.Add("X-Test-Session", sessionId.ToString());
        return request;
    }

}
