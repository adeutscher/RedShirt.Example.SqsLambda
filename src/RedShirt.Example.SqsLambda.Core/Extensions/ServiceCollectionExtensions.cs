using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace RedShirt.Example.SqsLambda.Core.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection ConfigureLambdaCore(this IServiceCollection services,
        IConfiguration configuration)
    {
        return services
            .Configure<MessageHandlerOptions>(configuration.GetSection(MessageHandlerOptions.SectionName))
            .AddSingleton<IMessageHandler, MessageHandler>();
    }
}
