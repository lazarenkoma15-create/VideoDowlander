using System.Text.Json.Serialization;

namespace VideoDownloader.Api.Models;

public sealed class VideoInfo
{
    [JsonPropertyName("title")]
    public string? Title { get; init; }

    [JsonPropertyName("thumbnail")]
    public string? Thumbnail { get; init; }

    [JsonPropertyName("duration")]
    public double? Duration { get; init; }

    [JsonPropertyName("formats")]
    public IReadOnlyList<YtDlpFormat> Formats { get; init; } = [];
}

public sealed class YtDlpFormat
{
    [JsonPropertyName("format_id")]
    public string? Id { get; init; }

    [JsonPropertyName("ext")]
    public string? Extension { get; init; }

    [JsonPropertyName("height")]
    public int? Height { get; init; }

    [JsonPropertyName("vcodec")]
    public string? VideoCodec { get; init; }

    [JsonPropertyName("acodec")]
    public string? AudioCodec { get; init; }

    [JsonPropertyName("tbr")]
    public double? TotalBitrate { get; init; }

    public bool HasVideo => !string.IsNullOrWhiteSpace(VideoCodec) && VideoCodec != "none";

    public bool HasAudio => !string.IsNullOrWhiteSpace(AudioCodec) && AudioCodec != "none";
}
