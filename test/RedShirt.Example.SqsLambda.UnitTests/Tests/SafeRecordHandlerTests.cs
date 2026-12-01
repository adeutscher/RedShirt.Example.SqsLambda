using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using RedShirt.Example.SqsLambda.Core;

namespace RedShirt.Example.SqsLambda.UnitTests.Tests;

public class SafeRecordHandlerTests
{
    [Fact]
    public async Task HandleAsync_ShouldReturnFalse()
    {
        var messageString = Guid.NewGuid().ToString();

        var messageHandler = new Mock<IMessageHandler>(MockBehavior.Strict);
        messageHandler.Setup(s => s.HandleMessageAsync(messageString, It.IsAny<CancellationToken>()))
            .Returns(() => throw new Exception("BOOM"));

        var safeHandler = new SafeRecordHandler(new NullLogger<SafeRecordHandler>(), messageHandler.Object);

        var cts = new CancellationTokenSource();
        var result = await safeHandler.HandleAsync(new SQSEvent.SQSMessage {Body = messageString}, cts.Token);
        Assert.False(result);

        messageHandler.Verify(m => m.HandleMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        messageHandler.Verify(m => m.HandleMessageAsync(messageString, cts.Token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ShouldReturnTrue()
    {
        var messageString = Guid.NewGuid().ToString();

        var messageHandler = new Mock<IMessageHandler>(MockBehavior.Strict);
        messageHandler.Setup(s => s.HandleMessageAsync(messageString, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var safeHandler = new SafeRecordHandler(new NullLogger<SafeRecordHandler>(), messageHandler.Object);

        var cts = new CancellationTokenSource();
        var result = await safeHandler.HandleAsync(new SQSEvent.SQSMessage {Body = messageString}, cts.Token);
        Assert.True(result);

        messageHandler.Verify(m => m.HandleMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        messageHandler.Verify(m => m.HandleMessageAsync(messageString, cts.Token), Times.Once);
    }

    [Fact]
    public async Task HandleAsync_ShouldLogExceptionWithMessageId()
    {
        var messageId = Guid.NewGuid().ToString();
        // Braces in the exception message must not be treated as a log template.
        var exception = new InvalidOperationException("BOOM {not a placeholder}");

        var messageHandler = new Mock<IMessageHandler>(MockBehavior.Strict);
        messageHandler.Setup(s => s.HandleMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(exception);

        var logger = new CapturingLogger<SafeRecordHandler>();
        var safeHandler = new SafeRecordHandler(logger, messageHandler.Object);

        var result = await safeHandler.HandleAsync(new SQSEvent.SQSMessage {MessageId = messageId, Body = "x"},
            TestContext.Current.CancellationToken);
        Assert.False(result);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Error, entry.Level);
        Assert.Same(exception, entry.Exception);
        Assert.Equal(messageId, entry.State["MessageId"]);
    }

    [Fact]
    public async Task HandleAsync_Cancelled_ShouldLogWarningAndReturnFalse()
    {
        var messageHandler = new Mock<IMessageHandler>(MockBehavior.Strict);
        messageHandler.Setup(s => s.HandleMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .Returns((string _, CancellationToken token) => Task.Delay(Timeout.Infinite, token));

        var logger = new CapturingLogger<SafeRecordHandler>();
        var safeHandler = new SafeRecordHandler(logger, messageHandler.Object);

        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        var result = await safeHandler.HandleAsync(new SQSEvent.SQSMessage {MessageId = "abc", Body = "x"}, cts.Token);

        Assert.False(result);
        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.IsAssignableFrom<OperationCanceledException>(entry.Exception);
    }

    [Fact]
    public async Task HandleAsync_ShouldLogWithinMessageIdScope()
    {
        var messageHandler = new Mock<IMessageHandler>(MockBehavior.Strict);
        messageHandler.Setup(s => s.HandleMessageAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("BOOM"));

        var logger = new CapturingLogger<SafeRecordHandler>();
        var safeHandler = new SafeRecordHandler(logger, messageHandler.Object);

        await safeHandler.HandleAsync(new SQSEvent.SQSMessage {MessageId = "abc", Body = "x"},
            TestContext.Current.CancellationToken);

        var entry = Assert.Single(logger.Entries);
        var scope = Assert.IsAssignableFrom<IReadOnlyDictionary<string, object?>>(Assert.Single(entry.Scopes));
        Assert.Equal("abc", scope["MessageId"]);
    }
}
