using System.ComponentModel;
using System.Diagnostics;
using VideoDownloader.Api.Services;

namespace VideoDownloader.Api.Tools;

public sealed class FfmpegService
{
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(10);
    private readonly string _executablePath;
    private readonly ILogger<FfmpegService> _logger;

    public FfmpegService(
        IConfiguration configuration,
        IWebHostEnvironment environment,
        ILogger<FfmpegService> logger)
    {
        _executablePath = ToolPathResolver.Resolve(
            configuration["Tools:FfmpegPath"] ?? "ffmpeg",
            "ffmpeg",
            "Tools/bin/ffmpeg.exe",
            environment.ContentRootPath);
        _logger = logger;
    }

    public async Task EnsureAvailableAsync(CancellationToken cancellationToken)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = _executablePath,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            }
        };

        process.StartInfo.ArgumentList.Add("-version");

        try
        {
            if (!process.Start())
            {
                throw CreateUnavailableException();
            }
        }
        catch (Win32Exception exception)
        {
            _logger.LogError(exception, "Не удалось запустить FFmpeg.");
            throw CreateUnavailableException(exception);
        }

        var outputTask = process.StandardOutput.ReadToEndAsync();
        var errorTask = process.StandardError.ReadToEndAsync();
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(CheckTimeout);

        try
        {
            await process.WaitForExitAsync(timeoutSource.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            TryKill(process);
            _logger.LogWarning("Проверка FFmpeg превысила допустимое время.");
            throw new VideoProcessingException(
                "FFmpeg не ответил за отведённое время.",
                VideoProcessingErrorKind.Timeout);
        }
        catch (OperationCanceledException)
        {
            TryKill(process);
            throw;
        }

        await Task.WhenAll(outputTask, errorTask);

        if (process.ExitCode != 0)
        {
            _logger.LogError("FFmpeg завершил проверку с кодом {ExitCode}.", process.ExitCode);
            throw CreateUnavailableException();
        }
    }

    public void AddYtDlpLocationArguments(ICollection<string> arguments)
    {
        if (string.Equals(_executablePath, "ffmpeg", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        arguments.Add("--ffmpeg-location");
        arguments.Add(_executablePath);
    }

    private static VideoProcessingException CreateUnavailableException(Exception? exception = null) =>
        new(
            "FFmpeg не найден. Установите FFmpeg или укажите путь в Tools:FfmpegPath.",
            VideoProcessingErrorKind.ToolUnavailable,
            exception);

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
}
