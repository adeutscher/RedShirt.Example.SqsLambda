using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.Logging;
using RedShirt.Example.SqsLambda.Core;

namespace RedShirt.Example.SqsLambda;

public interface ISafeRecordHandler
{
    Task<bool> HandleAsync(SQSEvent.SQSMessage message, CancellationToken cancellationToken = default);
}

internal class SafeRecordHandler(ILogger<SafeRecordHandler> logger, IMessageHandler messageHandler) : ISafeRecordHandler
{
    public async Task<bool> HandleAsync(SQSEvent.SQSMessage message, CancellationToken cancellationToken = default)
    {
        try
        {
            await messageHandler.HandleMessageAsync(message.Body, cancellationToken);
            return true;
        }
        catch (OperationCanceledException e) when (cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(e, "Cancelled message {MessageId} near the Lambda timeout", message.MessageId);
            return false;
        }
        catch (Exception e)
        {
            logger.LogError(e, "Failed to process message {MessageId}", message.MessageId);
            return false;
        }
    }
}