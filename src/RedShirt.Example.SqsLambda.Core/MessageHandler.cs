using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RedShirt.Example.SqsLambda.Core;

public interface IMessageHandler
{
    Task HandleMessageAsync(string message, CancellationToken cancellationToken = default);
}

public class MessageHandler(ILogger<MessageHandler> logger, IOptions<MessageHandlerOptions> options) : IMessageHandler
{
    public Task HandleMessageAsync(string message, CancellationToken cancellationToken = default)
    {
        // Replace with real work. Throwing marks just this message as failed, so SQS retries only it.
        var maxBodyLength = options.Value.MaxBodyLength;
        if (maxBodyLength > 0 && message.Length > maxBodyLength)
        {
            throw new ArgumentException(
                $"Message body is {message.Length} characters, more than the limit of {maxBodyLength}.",
                nameof(message));
        }

        // Avoid logging message bodies, which may hold sensitive data.
        logger.LogInformation("Handled message of {Length} characters", message.Length);
        return Task.CompletedTask;
    }
}
