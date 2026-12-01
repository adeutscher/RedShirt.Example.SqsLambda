using Microsoft.Extensions.Logging;

namespace RedShirt.Example.SqsLambda.Core;

public interface IMessageHandler
{
    Task HandleMessageAsync(string message, CancellationToken cancellationToken = default);
}

public class MessageHandler(ILogger<MessageHandler> logger) : IMessageHandler
{
    public Task HandleMessageAsync(string message, CancellationToken cancellationToken = default)
    {
        // Replace with real work. Avoid logging message bodies, which may hold sensitive data.
        logger.LogInformation("Handled message of {Length} characters", message.Length);
        return Task.CompletedTask;
    }
}
