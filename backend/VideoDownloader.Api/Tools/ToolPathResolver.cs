namespace VideoDownloader.Api.Tools;

internal static class ToolPathResolver
{
    public static string Resolve(
        string configuredPath,
        string defaultCommand,
        string localRelativePath,
        string contentRootPath)
    {
        if (!string.Equals(configuredPath, defaultCommand, StringComparison.OrdinalIgnoreCase))
        {
            return ResolveConfiguredPath(configuredPath, contentRootPath);
        }

        var localPath = Path.GetFullPath(Path.Combine(contentRootPath, localRelativePath));
        return File.Exists(localPath) ? localPath : defaultCommand;
    }

    private static string ResolveConfiguredPath(string path, string contentRootPath) =>
        Path.IsPathRooted(path) ||
        path.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) < 0
            ? path
            : Path.GetFullPath(Path.Combine(contentRootPath, path));
}
