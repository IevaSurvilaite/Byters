using LinkSpace.Api.Hubs;

namespace LinkSpace.Api.Accounts;

/// <summary>Registers the account deletion module, so Program.cs needs only two lines.</summary>
public static class AccountModule
{
    public static IServiceCollection AddAccountModule(this IServiceCollection services)
    {
        services.AddSingleton<IUserConnectionRegistry, UserConnectionRegistry>();
        services.AddScoped<IAccountRepository, AccountRepository>();
        services.AddScoped<IAccountService, AccountService>();
        return services;
    }

    public static WebApplication MapAccountModule(this WebApplication app) =>
        app.MapAccountEndpoints();
}
