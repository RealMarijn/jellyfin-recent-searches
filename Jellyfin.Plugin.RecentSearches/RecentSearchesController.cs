using System.ComponentModel.DataAnnotations;
using MediaBrowser.Controller.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Jellyfin.Plugin.RecentSearches;

public record AddSearchRequest([Required, StringLength(200)] string Term, [StringLength(200)] string? Replaces);

/// <summary>
/// Every call works on the signed-in user's own searches only.
/// </summary>
[ApiController]
[Authorize]
[Route("RecentSearches")]
public class RecentSearchesController(RecentSearchStore store, IAuthorizationContext authorization) : ControllerBase
{
    [HttpGet]
    public Task<ActionResult<IReadOnlyList<string>>> Get() => ForUser(store.Get);

    [HttpPost]
    public Task<ActionResult<IReadOnlyList<string>>> Add([FromBody] AddSearchRequest request)
    {
        var max = Math.Clamp(Plugin.Instance?.Configuration.MaxEntries ?? 10, 1, 100);
        return ForUser(user => store.Add(user, request.Term.Trim(), request.Replaces?.Trim(), max));
    }

    [HttpDelete]
    public Task<ActionResult<IReadOnlyList<string>>> Remove([FromQuery] string? term) =>
        ForUser(user => string.IsNullOrEmpty(term) ? store.Clear(user) : store.Remove(user, term));

    /// <summary>The script itself holds no user data, and loads before anyone is signed in.</summary>
    [HttpGet("client.js")]
    [AllowAnonymous]
    public ActionResult ClientScript()
    {
        var type = typeof(Plugin);
        var stream = type.Assembly.GetManifestResourceStream($"{type.Namespace}.Web.recentSearches.js");
        if (stream is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "no-cache";
        return File(stream, "text/javascript; charset=utf-8");
    }

    private async Task<ActionResult<IReadOnlyList<string>>> ForUser(Func<Guid, IReadOnlyList<string>> action)
    {
        var info = await authorization.GetAuthorizationInfo(HttpContext).ConfigureAwait(false);

        // API keys are valid logins but don't belong to a user.
        return info.UserId == Guid.Empty ? Forbid() : Ok(action(info.UserId));
    }
}
