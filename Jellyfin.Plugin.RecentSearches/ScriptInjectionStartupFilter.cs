using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;

namespace Jellyfin.Plugin.RecentSearches;

/// <summary>
/// Adds the client script to the web client's index page while it is being served.
/// Nothing on disk is changed, so read-only and root-owned web folders are fine.
/// </summary>
public class ScriptInjectionStartupFilter : IStartupFilter
{
    // Relative to /web/, so it also works when Jellyfin runs under a base URL.
    private static readonly string _scriptTag =
        $"<script defer src=\"../RecentSearches/client.js?v={typeof(Plugin).Assembly.GetName().Version}\"></script>";

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use(InjectAsync);
        next(app);
    };

    private static bool IsIndexPage(HttpRequest request)
    {
        var path = request.Path.Value;
        return HttpMethods.IsGet(request.Method)
            && path is not null
            && (path.EndsWith("/web/", StringComparison.OrdinalIgnoreCase)
                || path.EndsWith("/web/index.html", StringComparison.OrdinalIgnoreCase));
    }

    private static async Task InjectAsync(HttpContext context, RequestDelegate next)
    {
        if (!IsIndexPage(context.Request))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        // Always get the full, uncompressed page; otherwise there is nothing to edit.
        var requestHeaders = context.Request.Headers;
        requestHeaders.Remove("Accept-Encoding");
        requestHeaders.Remove("If-None-Match");
        requestHeaders.Remove("If-Modified-Since");
        requestHeaders.Remove("Range");

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        try
        {
            await next(context).ConfigureAwait(false);
        }
        finally
        {
            context.Response.Body = originalBody;
        }

        var body = buffer.ToArray();
        var isHtml = context.Response.ContentType?.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) == true;
        if (context.Response.StatusCode == StatusCodes.Status200OK && isHtml)
        {
            var html = Encoding.UTF8.GetString(body);
            var index = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            if (index >= 0)
            {
                body = Encoding.UTF8.GetBytes(html.Insert(index, _scriptTag));
                context.Response.ContentLength = body.Length;

                // These describe the original file, not the edited page.
                context.Response.Headers.Remove("ETag");
                context.Response.Headers.Remove("Last-Modified");
            }
        }

        if (body.Length > 0)
        {
            await originalBody.WriteAsync(body, context.RequestAborted).ConfigureAwait(false);
        }
    }
}
