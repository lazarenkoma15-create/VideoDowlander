using VideoDownloader.Api.Models;
using VideoDownloader.Api.Tools;

namespace VideoDownloader.Api.Services;

public sealed class DownloadService
{
    private readonly string _tempDirectory;
    private readonly VideoUrlValidator _urlValidator;
    private readonly YtDlpService _ytDlpService;
    private readonly FfmpegService _ffmpegService;
    private readonly ILogger<DownloadService> _logger;

    public DownloadService(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        VideoUrlValidator urlValidator,
        YtDlpService ytDlpService,
        FfmpegService ffmpegService,
        ILogger<DownloadService> logger)
    {
        var configuredDirectory = configuration["Storage:TempDirectory"] ?? "temp";
        _tempDirectory = Path.GetFullPath(
            Path.Combine(environment.ContentRootPath, configuredDirectory));
        _urlValidator = urlValidator;
        _ytDlpService = ytDlpService;
        _ffmpegService = ffmpegService;
        _logger = logger;
    }

    public async Task<DownloadResult> DownloadAsync(
        string url,
        string formatId,
        CancellationToken cancellationToken)
    {
        await _urlValidator.ValidateAsync(url, cancellationToken);
        var videoInfo = await _ytDlpService.GetVideoInfoAsync(url, cancellationToken);
        var selectedFormat = videoInfo.Formats.FirstOrDefault(format =>
            format.HasVideo &&
            !string.IsNullOrWhiteSpace(format.Id) &&
            string.Equals(format.Id, formatId, StringComparison.Ordinal));

        if (selectedFormat is null)
        {
            throw new VideoProcessingException("Выбранный формат недоступен для этого видео.");
        }

        if (!selectedFormat.HasAudio)
        {
            await _ffmpegService.EnsureAvailableAsync(cancellationToken);
        }

        Directory.CreateDirectory(_tempDirectory);
        var jobId = Guid.NewGuid().ToString("N");
        var outputTemplate = Path.Combine(_tempDirectory, $"{jobId}.%(ext)s");

        try
        {
            await _ytDlpService.DownloadAsync(
                url,
                selectedFormat,
                outputTemplate,
                cancellationToken);

            var filePath = FindDownloadedFile(jobId)
                ?? throw new VideoProcessingException("yt-dlp не создал итоговый файл.");
            var extension = Path.GetExtension(filePath).ToLowerInvariant();
            var stream = new FileStream(
                filePath,
                new FileStreamOptions
                {
                    Mode = FileMode.Open,
                    Access = FileAccess.Read,
                    Share = FileShare.Read,
                    BufferSize = 64 * 1024,
                    Options = FileOptions.Asynchronous |
                              FileOptions.SequentialScan |
                              FileOptions.DeleteOnClose
                });

            CleanupJobFiles(jobId, filePath);

            return new DownloadResult(
                stream,
                GetContentType(extension),
                $"video{extension}");
        }
        catch
        {
            CleanupJobFiles(jobId);
            throw;
        }
    }

    private string? FindDownloadedFile(string jobId) =>
        Directory
            .EnumerateFiles(_tempDirectory, $"{jobId}.*", SearchOption.TopDirectoryOnly)
            .Where(path =>
                !path.EndsWith(".part", StringComparison.OrdinalIgnoreCase) &&
                !path.EndsWith(".ytdl", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(File.GetLastWriteTimeUtc)
            .FirstOrDefault();

    private void CleanupJobFiles(string jobId, string? fileToKeep = null)
    {
        try
        {
            foreach (var filePath in Directory.EnumerateFiles(
                         _tempDirectory,
                         $"{jobId}.*",
                         SearchOption.TopDirectoryOnly))
            {
                if (!string.Equals(filePath, fileToKeep, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(filePath);
                }
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(exception, "Не удалось полностью очистить временные файлы задания.");
        }
    }

    private static string GetContentType(string extension) =>
        extension switch
        {
            ".mp4" => "video/mp4",
            ".webm" => "video/webm",
            ".mkv" => "video/x-matroska",
            _ => "application/octet-stream"
        };
}
