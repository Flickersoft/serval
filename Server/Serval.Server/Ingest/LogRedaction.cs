using System.Text.RegularExpressions;

namespace Serval.Server.Ingest;

/// <summary>
/// Removes camera credentials from text a subprocess wrote before it reaches a log. ffmpeg quotes
/// the whole input URL when it cannot open one, and a camera's URL is where its password lives.
///
/// <para>Separate from <see cref="Cameras.CameraStream.StripUserInfo"/>, which takes one URL and
/// has to give back an address that still works. This takes free text holding any number of URLs,
/// and errs towards hiding too much: an '@' later in a URL takes the host with it.</para>
/// </summary>
internal static partial class LogRedaction
{
    private const string Hidden = "***";

    public static string HideCredentials(string text) =>
        // Query first: an unescaped '@' in a query password would otherwise be read as the end of
        // the userinfo, and whatever followed it would survive.
        UserInfo().Replace(QueryPassword().Replace(text, "$1" + Hidden), "$1" + Hidden + "@");

    /// <summary>
    /// Everything from the scheme to the last '@' before whitespace. Not stopped at '/', '?' or
    /// '#', because a password holding one unescaped is still a password.
    /// </summary>
    [GeneratedRegex(@"(://)\S*@", RegexOptions.CultureInvariant)]
    private static partial Regex UserInfo();

    /// <summary>Cameras that serve HTTP-FLV commonly take the login as query parameters.</summary>
    [GeneratedRegex(
        @"([?&](?:password|passwd|pass|pwd|token)=)[^&\s]*",
        RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex QueryPassword();
}
