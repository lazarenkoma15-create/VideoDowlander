using System.ComponentModel;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using VideoDownloader.Api.Models;
using VideoDownloader.Api.Services;

namespace VideoDownloader.Api.Tools;

public sealed partial class YtDlpService
{
    private readonly string _executablePath;
    private readonly TimeSpan _metadataTimeout;
    private readonly TimeSpan _downloadTimeout;
    private readonly FfmpegService _ffmpegService;
    private readonly ILogger<YtDlpService> _logger;

    public YtDlpService(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        FfmpegService ffmpegService,
        ILogger<YtDlpService> logger)
    {
        _executablePath = ToolPathResolver.Resolve(
            configuration["Tools:YtDlpPath"] ?? "yt-dlp",
            "yt-dlp",
            "Tools/bin/yt-dlp.exe",
            environment.ContentRootPath);
        _metadataTimeout = TimeSpan.FromSeconds(
            configuration.GetValue("Tools:MetadataTimeoutSeconds", 30));
        _downloadTimeout = TimeSpan.FromSeconds(
            configuration.GetValue("Tools:DownloadTimeoutSeconds", 300));
        _ffmpegService = ffmpegService;
        _logger = logger;
    }

    public async Task<VideoInfo> GetVideoInfoAsync(
        string url,
        CancellationToken cancellationToken)
    {
        var arguments = new[]
        {
            "--dump-single-json",
            "--no-playlist",
            "--skip-download",
            "--no-warnings",
            "--",
            url
        };

        var result = await RunAsync(
            arguments,
            _metadataTimeout,
            "получение информации о видео",
            cancellationToken);

        try
        {
            return JsonSerializer.Deserialize<VideoInfo>(result.StandardOutput)
                   ?? throw new JsonException("yt-dlp вернул пустой JSON.");
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Не удалось прочитать JSON от yt-dlp.");
            throw new VideoProcessingException(
                "yt-dlp вернул некорректные данные о видео.",
                innerException: exception);
        }
    }

    public async Task DownloadAsync(
        string url,
        YtDlpFormat format,
        string outputTemplate,
        CancellationToken cancellationToken)
    {
        var arguments = new List<string>
        {
            "--no-playlist",
            "--no-progress",
            "--no-warnings",
            "--format",
            BuildFormatSelector(format),
            "--output",
            outputTemplate
        };

        if (!format.HasAudio)
        {
            arguments.Add("--merge-output-format");
            arguments.Add(GetMergeExtension(format.Extension));
            _ffmpegService.AddYtDlpLocationArguments(arguments);
        }

        arguments.Add("--");
        arguments.Add(url);

        await RunAsync(
            arguments,
            _downloadTimeout,
            "скачивание видео",
            cancellationToken);
    }

    private async Task<ProcessResult> RunAsync(
        IEnumerable<string> arguments,
        TimeSpan timeout,
        string operation,
        CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _executablePath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        foreach (var argument in arguments)
        {
            process.StartInfo.ArgumentList.Add(argument);
        }

        try
        {
            if (!process.Start())
            {
                throw CreateUnavailableException();
            }
        }
        catch (Win32Exception exception)
        {
            _logger.LogError(exception, "Не удалось запустить yt-dlp.");
            throw CreateUnavailableException(exception);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);

        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            _logger.LogWarning("Операция yt-dlp '{Operation}' превысила timeout {Timeout}.", operation, timeout);
            throw new VideoProcessingException(
                $"Превышено время ожидания операции: {operation}.",
                VideoProcessingErrorKind.Timeout);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            throw;
        }

        var standardOutput = await outputTask;
        var standardError = await errorTask;

        if (process.ExitCode != 0)
        {
            _logger.LogError(
                "yt-dlp завершил операцию '{Operation}' с кодом {ExitCode}: {Error}",
                operation,
                process.ExitCode,
                SanitizeError(standardError));

            throw new VideoProcessingException(
                operation == "получение информации о видео"
                    ? "Не удалось получить информацию о видео. Проверьте доступность видео."
                    : "Не удалось скачать выбранный формат видео.");
        }

        return new ProcessResult(standardOutput, standardError);
    }

    private static string BuildFormatSelector(YtDlpFormat format)
    {
        if (format.HasAudio)
        {
            return format.Id!;
        }

        var audioExtension = string.Equals(
            format.Extension,
            "mp4",
            StringComparison.OrdinalIgnoreCase)
            ? "m4a"
            : "webm";

        return $"{format.Id}+bestaudio[ext={audioExtension}]/{format.Id}+bestaudio/{format.Id}";
    }

    private static string GetMergeExtension(string? extension) =>
        extension?.ToLowerInvariant() switch
        {
            "mp4" => "mp4",
            "webm" => "webm",
            _ => "mkv"
        };

    private static VideoProcessingException CreateUnavailableException(Exception? exception = null) =>
        new(
            "yt-dlp не найден. Установите yt-dlp или укажите путь в Tools:YtDlpPath.",
            VideoProcessingErrorKind.ToolUnavailable,
            exception);

    private static string SanitizeError(string error)
    {
        var sanitized = UrlPattern().Replace(error, "[url]").Trim();
        const int maxLength = 800;
        return sanitized.Length <= maxLength ? sanitized : sanitized[..maxLength];
    }

    private static void TryKill(Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
        }
    }

    [GeneratedRegex(@"https?://\S+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlPattern();

    private sealed record ProcessResult(string StandardOutput, string StandardError);
}
