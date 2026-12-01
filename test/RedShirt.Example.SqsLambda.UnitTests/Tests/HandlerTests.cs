using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace RedShirt.Example.SqsLambda.UnitTests.Tests;

public class HandlerTests
{
    private static SQSEvent CreateEvent(int numberOfRecords)
    {
        var sqsEvent = new SQSEvent {Records = []};
        for (var i = 0; i < numberOfRecords; i++)
        {
            sqsEvent.Records.Add(new SQSEvent.SQSMessage
            {
                MessageId = Guid.NewGuid().ToString(),
                Body = Guid.NewGuid().ToString()
            });
        }

        return sqsEvent;
    }

    private static Handler CreateHandler(ISafeRecordHandler safeHandler, HandlerOptions? options = null,
        CapturingLogger<Handler>? logger = null)
    {
        return new Handler(logger ?? new CapturingLogger<Handler>(), Options.Create(options ?? new HandlerOptions()),
            safeHandler);
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(25, 13)]
    public async Task TestOneFailure(int numberOfJobs, int badEggIndex)
    {
        var sqsEvent = CreateEvent(numberOfJobs);
        var safeHandler = new Mock<ISafeRecordHandler>(MockBehavior.Strict);
        var cts = new CancellationTokenSource();

        for (var i = 0; i < numberOfJobs; i++)
        {
            safeHandler.Setup(s => s.HandleAsync(sqsEvent.Records[i], cts.Token)).ReturnsAsync(i != badEggIndex);
        }

        var result = await CreateHandler(safeHandler.Object).HandleAsync(sqsEvent, cts.Token);

        safeHandler.Verify(s => s.HandleAsync(It.IsAny<SQSEvent.SQSMessage>(), It.IsAny<CancellationToken>()),
            Times.Exactly(numberOfJobs));
        foreach (var record in sqsEvent.Records)
        {
            safeHandler.Verify(s => s.HandleAsync(record, cts.Token), Times.Once);
        }

        var badEgg = Assert.Single(result.BatchItemFailures);
        Assert.Equal(sqsEvent.Records[badEggIndex].MessageId, badEgg.ItemIdentifier);
    }

    [Fact]
    public async Task NullRecords_ShouldReturnNoFailures()
    {
        var safeHandler = new Mock<ISafeRecordHandler>(MockBehavior.Strict);

        var result = await CreateHandler(safeHandler.Object).HandleAsync(new SQSEvent(), CancellationToken.None);

        Assert.Empty(result.BatchItemFailures);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task ShouldNotExceedMaxConcurrency(int maxConcurrency)
    {
        var sqsEvent = CreateEvent(12);
        var current = 0;
        var peak = 0;

        var safeHandler = new Mock<ISafeRecordHandler>(MockBehavior.Strict);
        safeHandler.Setup(s => s.HandleAsync(It.IsAny<SQSEvent.SQSMessage>(), It.IsAny<CancellationToken>()))
            .Returns(async () =>
            {
                var now = Interlocked.Increment(ref current);
                InterlockedMax(ref peak, now);
                await Task.Delay(20);
                Interlocked.Decrement(ref current);
                return true;
            });

        var result = await CreateHandler(safeHandler.Object, new HandlerOptions {MaxConcurrency = maxConcurrency})
            .HandleAsync(sqsEvent, CancellationToken.None);

        Assert.Empty(result.BatchItemFailures);
        Assert.InRange(peak, 1, maxConcurrency);
    }

    [Fact]
    public async Task CancelledToken_ShouldSkipAllRecordsAndReportThemAsFailures()
    {
        var sqsEvent = CreateEvent(4);
        var safeHandler = new Mock<ISafeRecordHandler>(MockBehavior.Strict);
        var logger = new CapturingLogger<Handler>();

        var result = await CreateHandler(safeHandler.Object, logger: logger)
            .HandleAsync(sqsEvent, new CancellationToken(true));

        Assert.Equal(sqsEvent.Records.Select(r => r.MessageId), result.BatchItemFailures.Select(f => f.ItemIdentifier));
        var warning = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, warning.Level);
        Assert.Equal(4, warning.State["SkippedCount"]);
    }

    [Fact]
    public async Task RemainingTimeWithinBuffer_ShouldSkipAllRecords()
    {
        var sqsEvent = CreateEvent(3);
        var safeHandler = new Mock<ISafeRecordHandler>(MockBehavior.Strict);

        var result = await CreateHandler(safeHandler.Object, new HandlerOptions {TimeoutBufferMilliseconds = 1000})
            .HandleAsync(sqsEvent, TimeSpan.FromMilliseconds(500));

        Assert.Equal(3, result.BatchItemFailures.Count);
    }

    [Fact]
    public async Task DeadlineMidBatch_ShouldOnlyFailUnfinishedRecords()
    {
        var sqsEvent = CreateEvent(3);
        var slow = sqsEvent.Records[1];

        var safeHandler = new Mock<ISafeRecordHandler>(MockBehavior.Strict);
        safeHandler.Setup(s => s.HandleAsync(It.IsAny<SQSEvent.SQSMessage>(), It.IsAny<CancellationToken>()))
            .Returns(async (SQSEvent.SQSMessage message, CancellationToken token) =>
            {
                if (message != slow)
                {
                    return true;
                }

                // Mirrors SafeRecordHandler: a cancelled record reports failure instead of throwing.
                try
                {
                    await Task.Delay(Timeout.Infinite, token);
                    return true;
                }
                catch (OperationCanceledException)
                {
                    return false;
                }
            });

        var result = await CreateHandler(safeHandler.Object, new HandlerOptions {TimeoutBufferMilliseconds = 0})
            .HandleAsync(sqsEvent, TimeSpan.FromMilliseconds(200));

        var failure = Assert.Single(result.BatchItemFailures);
        Assert.Equal(slow.MessageId, failure.ItemIdentifier);
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int seen;
        do
        {
            seen = target;
            if (value <= seen)
            {
                return;
            }
        } while (Interlocked.CompareExchange(ref target, value, seen) != seen);
    }
}
