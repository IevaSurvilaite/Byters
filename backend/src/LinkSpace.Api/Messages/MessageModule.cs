namespace LinkSpace.Api.Messaging;

public static class MessageModule
{
    public static IServiceCollection AddMessageModule(this IServiceCollection services)
    {
        services.AddSingleton<IAttachmentStorage, FileSystemAttachmentStorage>();
        services.AddScoped<IMessageRepository, MessageRepository>();
        services.AddScoped<IMessageService, MessageService>();
        services.AddScoped<IMessageEventPublisher, SignalRMessageEventPublisher>();
        return services;
    }

    public static WebApplication MapMessageModule(this WebApplication app)
    {
        app.MapMessageEndpoints();
        return app;
    }
}
