namespace VideoDownloader.Api.Models;

public sealed record DownloadResult(Stream Content, string ContentType, string FileName);
