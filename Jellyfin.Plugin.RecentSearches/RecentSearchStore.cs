using System.Collections.Concurrent;
using System.Text.Json;
using MediaBrowser.Common.Configuration;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.RecentSearches;

/// <summary>
/// Keeps one JSON file per user: a list of search terms, newest first.
/// </summary>
public class RecentSearchStore
{
    private readonly ConcurrentDictionary<Guid, Lock> _locks = new();
    private readonly string _folder;
    private readonly ILogger<RecentSearchStore> _logger;

    public RecentSearchStore(IApplicationPaths paths, ILogger<RecentSearchStore> logger)
    {
        _folder = Path.Combine(paths.DataPath, "recent-searches");
        _logger = logger;
    }

    public IReadOnlyList<string> Get(Guid userId)
    {
        lock (LockFor(userId))
        {
            return Read(userId);
        }
    }

    /// <summary>
    /// Puts a term on top. <paramref name="replaces"/> is dropped, which lets the client
    /// swap a half-typed term for the finished one.
    /// </summary>
    public IReadOnlyList<string> Add(Guid userId, string term, string? replaces, int maxEntries) =>
        Update(userId, terms =>
        {
            terms.RemoveAll(t => Same(t, term) || (replaces is not null && Same(t, replaces)));
            terms.Insert(0, term);
            if (terms.Count > maxEntries)
            {
                terms.RemoveRange(maxEntries, terms.Count - maxEntries);
            }
        });

    public IReadOnlyList<string> Remove(Guid userId, string term) =>
        Update(userId, terms => terms.RemoveAll(t => Same(t, term)));

    public IReadOnlyList<string> Clear(Guid userId) => Update(userId, terms => terms.Clear());

    private static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

    private Lock LockFor(Guid userId) => _locks.GetOrAdd(userId, _ => new Lock());

    private string FileFor(Guid userId) => Path.Combine(_folder, userId.ToString("N") + ".json");

    private List<string> Update(Guid userId, Action<List<string>> change)
    {
        lock (LockFor(userId))
        {
            var terms = Read(userId);
            change(terms);

            Directory.CreateDirectory(_folder);
            var file = FileFor(userId);
            File.WriteAllText(file + ".tmp", JsonSerializer.Serialize(terms));
            File.Move(file + ".tmp", file, true);
            return terms;
        }
    }

    private List<string> Read(Guid userId)
    {
        var file = FileFor(userId);
        if (!File.Exists(file))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<List<string>>(File.ReadAllText(file)) ?? [];
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Ignoring unreadable recent searches file {File}", file);
            return [];
        }
    }
}
