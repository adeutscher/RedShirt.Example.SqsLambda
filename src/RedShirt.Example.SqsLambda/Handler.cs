using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RedShirt.Example.SqsLambda;

internal class Handler(
    ILogger<Handler> logger,
    IOptions<HandlerOptions> options,
    ISafeRecordHandler safeRecordHandler)
{
    /// <summary>
    ///     Handle a batch, cancelling work <see cref="HandlerOptions.TimeoutBufferMilliseconds" /> before the time
    ///     left in the invocation runs out.
    /// </summary>
    public async Task<SQSBatchResponse> HandleAsync(SQSEvent sqsEvent, TimeSpan remainingTime)
    {
        var budget = remainingTime - TimeSpan.FromMilliseconds(options.Value.TimeoutBufferMilliseconds);
        using var cts = new CancellationTokenSource(budget > TimeSpan.Zero ? budget : TimeSpan.Zero);
        return await HandleAsync(sqsEvent, cts.Token);
    }

    public async Task<SQSBatchResponse> HandleAsync(SQSEvent sqsEvent, CancellationToken cancellationToken)
    {
        var records = sqsEvent.Records ?? [];
        var succeeded = new bool[records.Count];
        var skipped = 0;

        var parallelOptions = new ParallelOptions
        {
            MaxDegreeOfParallelism = Math.Max(1, options.Value.MaxConcurrency)
        };

        // The token is not given to ParallelOptions, because that would throw instead of letting the remaining
        // records fall through as failures. Each record checks it before starting instead.
        await Parallel.ForEachAsync(Enumerable.Range(0, records.Count), parallelOptions, async (i, _) =>
        {
            if (cancellationToken.IsCancellationRequested)
            {
                Interlocked.Increment(ref skipped);
                return;
            }

            succeeded[i] = await safeRecordHandler.HandleAsync(records[i], cancellationToken);
        });

        if (skipped > 0)
        {
            logger.LogWarning("Skipped {SkippedCount} of {RecordCount} records near the Lambda timeout", skipped,
                records.Count);
        }

        var failures = new List<SQSBatchResponse.BatchItemFailure>();
        for (var i = 0; i < records.Count; i++)
        {
            if (!succeeded[i])
            {
                failures.Add(new SQSBatchResponse.BatchItemFailure
                {
                    ItemIdentifier = records[i].MessageId
                });
            }
        }

        return new SQSBatchResponse(failures);
    }
}
