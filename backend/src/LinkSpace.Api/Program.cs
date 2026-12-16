using LinkSpace.Api;
using LinkSpace.Api.Accounts;
using LinkSpace.Api.Auth;
using LinkSpace.Api.Conversations;
using LinkSpace.Api.Data;
using LinkSpace.Api.Hubs;
using LinkSpace.Api.Messaging;
using LinkSpace.Api.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Set the ConnectionStrings__DefaultConnection environment variable before starting the API.");
}

var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
if (allowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Configure at least one CORS origin in AllowedOrigins.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
    options
        .UseNpgsql(connectionString)
        .EnableDetailedErrors()
        .LogTo(Console.WriteLine, LogLevel.Warning));
builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>("database");
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSignalR();
builder.Services.AddOptions<AuthOptions>()
    .Bind(builder.Configuration.GetSection("Auth"))
    .Validate(options =>
            Uri.TryCreate(options.EmailVerificationBaseUrl, UriKind.Absolute, out var link) &&
            (link.Scheme == Uri.UriSchemeHttp || link.Scheme == Uri.UriSchemeHttps),
        "Auth:EmailVerificationBaseUrl must be an absolute HTTP or HTTPS URL.")
    .Validate(options =>
            options.VerificationResendCooldownSeconds >= 0 &&
            options.VerificationResendMaxPerDay > 0 &&
            options.SessionLifetimeDays > 0,
        "Authentication lifetimes and resend limits must be positive.")
    .ValidateOnStart();
builder.Services.Configure<SmtpOptions>(builder.Configuration.GetSection("Email:Smtp"));
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddConversationModule();
builder.Services.Configure<AttachmentStorageOptions>(builder.Configuration.GetSection("FileStorage"));
builder.Services.AddMessageModule();
builder.Services.AddAccountModule();
builder.Services
    .AddAuthentication("Session")
    .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>("Session", _ => { });
builder.Services.AddAuthorization();
builder.Services.AddCors(options => options.AddDefaultPolicy(policy =>
    policy.WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials()));

var app = builder.Build();

try
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    var canConnect = await db.Database.CanConnectAsync();
    Console.WriteLine(canConnect
        ? "DATABASE CONNECTION SUCCESSFUL!"
        : "DATABASE CONNECTION FAILED!");
}
catch (Exception ex)
{
    Console.WriteLine("DATABASE CONNECTION FAILED!");
    Console.WriteLine(ex.ToString());
}


app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = (context, report) =>
        context.Response.WriteAsJsonAsync(new
        {
            status = report.Status.ToString(),
            components = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    error = entry.Value.Exception?.Message
                })
        })
});

app.MapAuthEndpoints();
app.MapUserEndpoints();
app.MapConversationModule();
app.MapMessageModule();
app.MapAccountModule();
app.MapHub<ChatHub>("/hubs/chat").RequireAuthorization();

app.Run();

public partial class Program
{
}
