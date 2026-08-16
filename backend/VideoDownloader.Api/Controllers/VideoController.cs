using Microsoft.AspNetCore.Mvc;
using VideoDownloader.Api.DTOs;
using VideoDownloader.Api.Services;

namespace VideoDownloader.Api.Controllers;

[ApiController]
[Route("api/video")]
public sealed class VideoController(
    VideoService videoService,
    DownloadService downloadService,
    ILogger<VideoController> logger) : ControllerBase
{
    [HttpPost("info")]
    [ProducesResponseType<VideoInfoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<ActionResult<VideoInfoResponse>> GetInfo(
        [FromBody] VideoInfoRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return RequestProblem("Ссылка на видео обязательна.");
        }

        try
        {
            return Ok(await videoService.GetVideoInfoAsync(request.Url.Trim(), cancellationToken));
        }
        catch (InvalidVideoUrlException exception)
        {
            return RequestProblem(exception.Message);
        }
        catch (VideoProcessingException exception)
        {
            return ProcessingProblem(exception);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Непредвиденная ошибка при получении информации о видео.");
            return UnexpectedProblem();
        }
    }

    [HttpPost("download")]
    [Produces("application/octet-stream", "video/mp4", "video/webm", "video/x-matroska")]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> Download(
        [FromBody] DownloadRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Url) || string.IsNullOrWhiteSpace(request.FormatId))
        {
            return RequestProblem("Ссылка и идентификатор формата обязательны.");
        }

        try
        {
            var result = await downloadService.DownloadAsync(
                request.Url.Trim(),
                request.FormatId.Trim(),
                cancellationToken);

            return File(result.Content, result.ContentType, result.FileName);
        }
        catch (InvalidVideoUrlException exception)
        {
            return RequestProblem(exception.Message);
        }
        catch (VideoProcessingException exception)
        {
            return ProcessingProblem(exception);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Непредвиденная ошибка при скачивании видео.");
            return UnexpectedProblem();
        }
    }

    private ObjectResult RequestProblem(string detail) =>
        Problem(
            title: "Некорректный запрос",
            detail: detail,
            statusCode: StatusCodes.Status400BadRequest);

    private ObjectResult ProcessingProblem(VideoProcessingException exception)
    {
        var statusCode = exception.Kind switch
        {
            VideoProcessingErrorKind.Timeout => StatusCodes.Status504GatewayTimeout,
            VideoProcessingErrorKind.ToolUnavailable => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status502BadGateway
        };

        return Problem(
            title: "Не удалось обработать видео",
            detail: exception.Message,
            statusCode: statusCode);
    }

    private ObjectResult UnexpectedProblem() =>
        Problem(
            title: "Внутренняя ошибка сервера",
            detail: "Не удалось обработать запрос.",
            statusCode: StatusCodes.Status500InternalServerError);
}
