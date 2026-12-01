namespace RedShirt.Example.SqsLambda;

/// <summary>
///     Settings for <see cref="Handler" />, bound from the "Handler" configuration section
///     (for example the HANDLER__MAXCONCURRENCY environment variable).
/// </summary>
public class HandlerOptions
{
    public const string SectionName = "Handler";

    /// <summary>
    ///     Most records processed at the same time. Batches can hold far more than 10 records when the event source
    ///     mapping has a batching window, so this keeps a large batch from starting every record at once.
    /// </summary>
    public int MaxConcurrency { get; set; } = 10;

    /// <summary>
    ///     Time kept back before the Lambda deadline. When it is reached, in-flight records are cancelled and records
    ///     not yet started are skipped. Both are reported as batch item failures, so only they are retried, instead of
    ///     the whole batch failing on a timeout.
    /// </summary>
    public int TimeoutBufferMilliseconds { get; set; } = 1000;
}
