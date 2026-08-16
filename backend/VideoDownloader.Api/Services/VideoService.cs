using VideoDownloader.Api.DTOs;
using VideoDownloader.Api.Models;
using VideoDownloader.Api.Tools;

namespace VideoDownloader.Api.Services;

public sealed class VideoService(
    VideoUrlValidator urlValidator,
    YtDlpService ytDlpService)
{
    public async Task<VideoInfoResponse> GetVideoInfoAsync(
        string url,
        CancellationToken cancellationToken)
    {
        await urlValidator.ValidateAsync(url, cancellationToken);
        var videoInfo = await ytDlpService.GetVideoInfoAsync(url, cancellationToken);
        var formats = SelectFormats(videoInfo.Formats);

        if (formats.Count == 0)
        {
            throw new VideoProcessingException("Для этого видео не найдено доступных форматов.");
        }

        var duration = videoInfo.Duration is > 0
            ? (int)Math.Min(Math.Round(videoInfo.Duration.Value), int.MaxValue)
            : 0;

        return new VideoInfoResponse
        {
            Title = string.IsNullOrWhiteSpace(videoInfo.Title) ? "Видео" : videoInfo.Title,
            Thumbnail = videoInfo.Thumbnail ?? string.Empty,
            Duration = duration,
            Formats = formats
        };
    }

    private static IReadOnlyList<VideoFormat> SelectFormats(
        IEnumerable<YtDlpFormat> sourceFormats) =>
        sourceFormats
            .Where(IsUsableVideoFormat)
            .GroupBy(format => format.Height!.Value)
            .Select(group => group
                .OrderByDescending(format => format.Extension == "mp4")
                .ThenByDescending(format => format.HasAudio)
                .ThenByDescending(format => format.TotalBitrate ?? 0)
                .First())
            .OrderByDescending(format => format.Height)
            .Select(format => new VideoFormat
            {
                Id = format.Id!,
                Quality = $"{format.Height}p",
                Extension = format.Extension!.ToLowerInvariant()
            })
            .ToArray();

    private static bool IsUsableVideoFormat(YtDlpFormat format) =>
        format.HasVideo &&
        format.Height is > 0 &&
        !string.IsNullOrWhiteSpace(format.Id) &&
        format.Extension is "mp4" or "webm";
}
