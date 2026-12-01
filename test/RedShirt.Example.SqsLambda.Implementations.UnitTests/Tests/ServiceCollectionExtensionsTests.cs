using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using RedShirt.Example.SqsLambda.Core;
using RedShirt.Example.SqsLambda.Implementations.Extensions;

namespace RedShirt.Example.SqsLambda.Implementations.UnitTests.Tests;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void ConfigureLambdaImplementations_ShouldRegisterHandlerAndBindOptions()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["MessageHandler:MaxBodyLength"] = "42"
            })
            .Build();

        using var provider = new ServiceCollection()
            .AddLogging()
            .ConfigureLambdaImplementations(configuration)
            .BuildServiceProvider();

        Assert.IsType<MessageHandler>(provider.GetRequiredService<IMessageHandler>());
        Assert.Equal(42, provider.GetRequiredService<IOptions<MessageHandlerOptions>>().Value.MaxBodyLength);
    }
}
