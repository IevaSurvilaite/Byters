using LinkSpace.Api.Channels;

namespace LinkSpace.Api.Conversations;

/// <summary>
/// Registers everything of the conversations and channels module, so Program.cs needs only two lines.
/// </summary>
public static class ConversationModule
{
    public static IServiceCollection AddConversationModule(this IServiceCollection services)
    {
        services.AddScoped<IConversationRepository, ConversationRepository>();
        services.AddScoped<IConversationService, ConversationService>();
        services.AddScoped<IChannelRepository, ChannelRepository>();
        services.AddScoped<IChannelService, ChannelService>();
        return services;
    }

    public static WebApplication MapConversationModule(this WebApplication app)
    {
        app.MapConversationEndpoints();
        app.MapChannelEndpoints();
        return app;
    }
}
