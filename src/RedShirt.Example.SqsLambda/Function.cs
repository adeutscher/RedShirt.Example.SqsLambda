using Amazon.Lambda.Core;
using Amazon.Lambda.Serialization.SystemTextJson;
using Amazon.Lambda.SQSEvents;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RedShirt.Example.SqsLambda.Extensions;
using RedShirt.Example.SqsLambda.Implementations.Extensions;
using Serilog;
using Serilog.Context;
using Serilog.Formatting.Compact;
using LogLevel = Microsoft.Extensions.Logging.LogLevel;

// Assembly attribute to enable the Lambda function's JSON input to be converted into a .NET class.
[assembly: LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]

namespace RedShirt.Example.SqsLambda;

public class Function
{
    internal IServiceProvider? ServiceProvider;

    /// <summary>
    ///     Default constructor. This constructor is used by Lambda to construct the instance. When invoked in a Lambda
    ///     environment
    ///     the AWS credentials will come from the IAM role associated with the function and the AWS region will be set to the
    ///     region the Lambda function is executed in.
    /// </summary>
    public Function()
    {
    }

    internal void ConfirmDependencyInjection()
    {
        /*
         * Important note: Do not attempt to add the ILambdaContext to dependency injection.
         *                  The object is not refreshed with each invocation of the Lambda.
         */

        if (ServiceProvider is not null)
        {
            return;
        }

        var configuration = new ConfigurationBuilder()
            .AddEnvironmentVariablesWithSegmentSupport()
            .Build();

        var loggerConfiguration = new LoggerConfiguration()
            // Need to set a minimum log level in both Serilog-land and Microsoft-land
            .MinimumLevel.Verbose()
            .Enrich.FromLogContext();

        // JSON by default, so CloudWatch Logs Insights can query properties such as MessageId and AwsRequestId.
        // LOGFORMAT=Text gives a human-readable line instead, which is easier to read locally.
        Log.Logger = (string.Equals(configuration["LogFormat"], "Text", StringComparison.OrdinalIgnoreCase)
                ? loggerConfiguration.WriteTo.Console(outputTemplate:
                    "{Level:u3} {Message:l} {Properties:j}{NewLine}{Exception}")
                : loggerConfiguration.WriteTo.Console(new RenderedCompactJsonFormatter()))
            .CreateLogger();

        if (!Enum.TryParse<LogLevel>(configuration["LogLevel"], out var logLevel))
        {
            logLevel = LogLevel.Warning;
        }

        var provider = new ServiceCollection()
            .AddLogging(loggingBuilder =>
                loggingBuilder
                    .AddSerilog(dispose: true)
                    .SetMinimumLevel(logLevel))
            .AddOptions()
            .Configure<HandlerOptions>(configuration.GetSection(HandlerOptions.SectionName))
            .AddSingleton<Handler>()
            .AddSingleton<ISafeRecordHandler, SafeRecordHandler>()
            .ConfigureLambdaImplementations(configuration)
            .BuildServiceProvider();

        ServiceProvider = provider;
    }

    /// <summary>
    ///     This method is called for every Lambda invocation. This method takes in an SQS event object and can be used
    ///     to respond to SQS messages.
    /// </summary>
    /// <param name="evnt">The event for the Lambda function handler to process.</param>
    /// <param name="context">The ILambdaContext that provides methods for logging and describing the Lambda environment.</param>
    /// <returns></returns>
    public async Task<SQSBatchResponse> FunctionHandler(SQSEvent evnt, ILambdaContext context)
    {
        ConfirmDependencyInjection();

        // Every log line written while handling this invocation carries the request ID.
        using (LogContext.PushProperty("AwsRequestId", context.AwsRequestId))
        {
            return await ServiceProvider!.GetRequiredService<Handler>().HandleAsync(evnt, context.RemainingTime);
        }
    }
}