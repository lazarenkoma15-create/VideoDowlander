namespace VideoDownloader.Api.DTOs;

public sealed class DownloadRequest
{
    public string Url { get; init; } = string.Empty;

    public string FormatId { get; init; } = string.Empty;
}
