using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace RedShirt.Example.SqsLambda.Core.UnitTests.Tests;

public class MessageHandlerTests
{
    private static MessageHandler CreateHandler(int maxBodyLength)
    {
        return new MessageHandler(NullLogger<MessageHandler>.Instance,
            Options.Create(new MessageHandlerOptions {MaxBodyLength = maxBodyLength}));
    }

    [Theory]
    [InlineData(0, 10_000)]
    [InlineData(5, 5)]
    [InlineData(5, 0)]
    public async Task HandleMessageAsync_WithinLimit_ShouldSucceed(int maxBodyLength, int bodyLength)
    {
        await CreateHandler(maxBodyLength).HandleMessageAsync(new string('x', bodyLength),
            TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HandleMessageAsync_OverLimit_ShouldThrow()
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(() =>
            CreateHandler(5).HandleMessageAsync("123456", TestContext.Current.CancellationToken));

        Assert.Equal("message", exception.ParamName);
    }
}
