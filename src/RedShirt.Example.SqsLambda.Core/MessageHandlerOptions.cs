namespace RedShirt.Example.SqsLambda.Core;

/// <summary>
///     Example settings for <see cref="MessageHandler" />, bound from the "MessageHandler" configuration section
///     (for example the MESSAGEHANDLER__MAXBODYLENGTH environment variable). Replace with your own.
/// </summary>
public class MessageHandlerOptions
{
    public const string SectionName = "MessageHandler";

    /// <summary>
    ///     Longest message body accepted, in characters. Longer messages fail. 0 means no limit.
    /// </summary>
    public int MaxBodyLength { get; set; }
}
