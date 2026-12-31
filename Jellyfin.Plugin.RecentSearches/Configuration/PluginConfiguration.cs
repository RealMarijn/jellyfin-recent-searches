using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.RecentSearches.Configuration;

public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets how many searches are kept per user.</summary>
    public int MaxEntries { get; set; } = 10;
}
