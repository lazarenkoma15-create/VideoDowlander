using System.Net;
using System.Net.Sockets;

namespace VideoDownloader.Api.Services;

public sealed class VideoUrlValidator(ILogger<VideoUrlValidator> logger)
{
    private static readonly HashSet<string> AllowedHosts = new(StringComparer.OrdinalIgnoreCase)
    {
        "youtube.com",
        "www.youtube.com",
        "youtu.be"
    };

    public async Task ValidateAsync(string url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new InvalidVideoUrlException("Укажите корректную ссылку с протоколом http или https.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo) ||
            !AllowedHosts.Contains(uri.DnsSafeHost) ||
            !IsAllowedPort(uri))
        {
            throw new InvalidVideoUrlException("Поддерживаются только ссылки YouTube.");
        }

        IPAddress[] addresses;

        try
        {
            addresses = await Dns.GetHostAddressesAsync(uri.DnsSafeHost, cancellationToken);
        }
        catch (SocketException exception)
        {
            logger.LogWarning(exception, "Не удалось проверить DNS-адрес видеосервиса.");
            throw new InvalidVideoUrlException("Не удалось проверить адрес видеосервиса.");
        }

        if (addresses.Length == 0 || addresses.Any(address => !IsPublicAddress(address)))
        {
            throw new InvalidVideoUrlException("Локальные и внутренние сетевые адреса запрещены.");
        }
    }

    private static bool IsAllowedPort(Uri uri) =>
        uri.IsDefaultPort ||
        (uri.Scheme == Uri.UriSchemeHttp && uri.Port == 80) ||
        (uri.Scheme == Uri.UriSchemeHttps && uri.Port == 443);

    private static bool IsPublicAddress(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        if (IPAddress.IsLoopback(address) ||
            address.Equals(IPAddress.Any) ||
            address.Equals(IPAddress.IPv6Any))
        {
            return false;
        }

        var bytes = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            return bytes[0] != 0 &&
                   bytes[0] != 10 &&
                   bytes[0] != 127 &&
                   !(bytes[0] == 100 && bytes[1] is >= 64 and <= 127) &&
                   !(bytes[0] == 169 && bytes[1] == 254) &&
                   !(bytes[0] == 172 && bytes[1] is >= 16 and <= 31) &&
                   !(bytes[0] == 192 && bytes[1] == 168) &&
                   !(bytes[0] == 198 && bytes[1] is 18 or 19) &&
                   bytes[0] < 224;
        }

        return !address.IsIPv6LinkLocal &&
               !address.IsIPv6Multicast &&
               !address.IsIPv6SiteLocal &&
               (bytes[0] & 0xFE) != 0xFC;
    }
}
