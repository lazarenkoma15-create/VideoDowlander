namespace VideoDownloader.Api.Models;

public sealed class VideoFormat
{
    public string Id { get; init; } = string.Empty;

    public string Quality { get; init; } = string.Empty;

    public string Extension { get; init; } = string.Empty;
}
