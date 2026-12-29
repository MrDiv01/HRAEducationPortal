using System.Text.RegularExpressions;

namespace HRAEducationPortal.Helpers;

public static class VideoEmbedHelper
{
    private static readonly Regex IframeSrcRegex = new(
        @"<iframe[^>]+src\s*=\s*[""']([^""']+)[""']",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex WatchIdRegex = new(
        @"youtube\.com/watch\?(?:[^""'\s>]*&)?v=([a-zA-Z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ShortIdRegex = new(
        @"youtu\.be/([a-zA-Z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex ShortsIdRegex = new(
        @"youtube\.com/shorts/([a-zA-Z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex EmbedIdRegex = new(
        @"youtube\.com/embed/([a-zA-Z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex NoCookieEmbedIdRegex = new(
        @"youtube-nocookie\.com/embed/([a-zA-Z0-9_-]{11})",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>
    /// Converts watch links, short links, or full iframe HTML to a YouTube embed URL for iframe src.
    /// </summary>
    public static string? NormalizeYouTubeEmbedUrl(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var value = input.Trim();

        var iframeMatch = IframeSrcRegex.Match(value);
        if (iframeMatch.Success)
        {
            value = iframeMatch.Groups[1].Value.Trim();
        }

        value = value.Trim('"', '\'');

        var noCookieMatch = NoCookieEmbedIdRegex.Match(value);
        if (noCookieMatch.Success)
        {
            return $"https://www.youtube-nocookie.com/embed/{noCookieMatch.Groups[1].Value}";
        }

        var embedMatch = EmbedIdRegex.Match(value);
        if (embedMatch.Success)
        {
            return $"https://www.youtube.com/embed/{embedMatch.Groups[1].Value}";
        }

        var watchMatch = WatchIdRegex.Match(value);
        if (watchMatch.Success)
        {
            return $"https://www.youtube.com/embed/{watchMatch.Groups[1].Value}";
        }

        var shortMatch = ShortIdRegex.Match(value);
        if (shortMatch.Success)
        {
            return $"https://www.youtube.com/embed/{shortMatch.Groups[1].Value}";
        }

        var shortsMatch = ShortsIdRegex.Match(value);
        if (shortsMatch.Success)
        {
            return $"https://www.youtube.com/embed/{shortsMatch.Groups[1].Value}";
        }

        if (Uri.TryCreate(value, UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            && uri.Host.Contains("youtube", StringComparison.OrdinalIgnoreCase))
        {
            return uri.Scheme == Uri.UriSchemeHttps ? value : value.Replace("http://", "https://", StringComparison.OrdinalIgnoreCase);
        }

        return null;
    }

    public static string? GetYouTubeVideoId(string? input)
    {
        var embedUrl = NormalizeYouTubeEmbedUrl(input);
        if (string.IsNullOrWhiteSpace(embedUrl))
        {
            return null;
        }

        var embedMatch = EmbedIdRegex.Match(embedUrl);
        if (embedMatch.Success)
        {
            return embedMatch.Groups[1].Value;
        }

        var noCookieMatch = NoCookieEmbedIdRegex.Match(embedUrl);
        return noCookieMatch.Success ? noCookieMatch.Groups[1].Value : null;
    }

    public static string? GetYouTubeThumbnailUrl(string? input)
    {
        var videoId = GetYouTubeVideoId(input);
        return videoId is null ? null : $"https://img.youtube.com/vi/{videoId}/mqdefault.jpg";
    }
}
