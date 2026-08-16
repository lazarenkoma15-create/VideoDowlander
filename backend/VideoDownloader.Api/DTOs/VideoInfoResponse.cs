using VideoDownloader.Api.Models;

namespace VideoDownloader.Api.DTOs;

public sealed class VideoInfoResponse
{
    public string Title { get; init; } = string.Empty;

    public string Thumbnail { get; init; } = string.Empty;

    public int Duration { get; init; }

    public IReadOnlyList<VideoFormat> Formats { get; init; } = [];
}
