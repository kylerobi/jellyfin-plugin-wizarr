using System.Net;
using System.Text.RegularExpressions;
using Jellyfin.Plugin.Wizarr.Api;
using Microsoft.AspNetCore.Http;

namespace Jellyfin.Plugin.Wizarr;

/// <summary>
/// Sends people who join to the App Guide plugin's page (/guide), if it's installed and switched on in the settings.
/// </summary>
internal static partial class AppGuide
{
    // Plugins only come and go with a restart.
    private static readonly Lazy<bool> Installed = new(() =>
        AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Jellyfin.Plugin.AppGuide"));

    internal static bool IsInstalled => Installed.Value;

    internal static bool LinksOn => IsInstalled && WizarrConnection.Config.GuideMode is "links" or "instead";

    /// <summary>The guide on this server; on the main Jellyfin address when invites have their own.</summary>
    internal static string Address(string prefix)
    {
        var config = WizarrConnection.Config;
        var main = string.IsNullOrWhiteSpace(config.InvitePublicUrl) ? null : WizarrConnection.PublicUri(config.JellyfinPublicUrl);
        return main is null
            ? prefix[..^InviteProxyController.Segment.Length] + "/guide"
            : main.GetLeftPart(UriPartial.Path).TrimEnd('/') + "/guide";
    }

    /// <summary>Points links to Jellyfin's own download pages (the setup steps and the last page have them) at the guide.</summary>
    internal static string Link(string html, string guide)
        => JellyfinDownloads().Replace(html, m => m.Groups[1].Value + WebUtility.HtmlEncode(guide) + m.Groups[2].Value);

    /// <summary>
    /// Where to go in place of this page, or null to show it. The first setup step after joining goes to Wizarr's last page,
    /// which ends the sign-up, and that goes to the guide. Steps before joining, and invites to several servers, whose
    /// last page lists them all, stay as they are.
    /// </summary>
    internal static string? InsteadOf(HttpRequest request, string html, string prefix)
    {
        if (WizarrConnection.Config.GuideMode != "instead" || !HttpMethods.IsGet(request.Method)
            || request.HttpContext.Response.StatusCode != StatusCodes.Status200OK || request.Headers.ContainsKey("HX-Request"))
        {
            return null;
        }

        var path = request.Path.Value ?? string.Empty;
        var at = path.IndexOf(InviteProxyController.Segment + "/wizard/", StringComparison.Ordinal);
        var page = at < 0 ? string.Empty : path[(at + InviteProxyController.Segment.Length + "/wizard/".Length)..];
        if (page is "complete")
        {
            return Servers().Count(html) == 1 && JellyfinDownloads().IsMatch(html) ? Address(prefix) + "?joined=1" : null;
        }

        return (page is "post-wizard" || page.StartsWith("post-wizard/", StringComparison.Ordinal) || page.StartsWith("bundle/", StringComparison.Ordinal))
               && html.Contains("data-phase=\"post\"", StringComparison.Ordinal)
            ? prefix + "/wizard/complete"
            : null;
    }

    [GeneratedRegex("(\\bhref\\s*=\\s*[\"'])https?://(?:www\\.)?jellyfin\\.org/(?:downloads|clients)(?:[/?#][^\"']*)?([\"'])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex JellyfinDownloads();

    // The last page has one heading with this id for each server.
    [GeneratedRegex("\\bid=\"done-server-\\d+\"")]
    private static partial Regex Servers();
}
