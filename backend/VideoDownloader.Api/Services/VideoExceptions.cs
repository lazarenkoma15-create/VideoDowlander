namespace VideoDownloader.Api.Services;

public sealed class InvalidVideoUrlException : Exception
{
    public InvalidVideoUrlException(string message)
        : base(message)
    {
    }
}

public enum VideoProcessingErrorKind
{
    Failed,
    Timeout,
    ToolUnavailable
}

public sealed class VideoProcessingException : Exception
{
    public VideoProcessingException(
        string message,
        VideoProcessingErrorKind kind = VideoProcessingErrorKind.Failed,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public VideoProcessingErrorKind Kind { get; }
}
