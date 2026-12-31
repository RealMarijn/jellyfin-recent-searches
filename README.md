# Recent Searches for Jellyfin

Shows your recent searches on Jellyfin's search page. Click one to search it again, remove one with the ×, or clear them all.

![Recent searches on the search page](screenshot.png)

- History is saved per user on the server, so it follows you between devices.
- Works in browsers and in apps that load the server's web interface, such as Jellyfin for Android and iOS. Native apps such as Swiftfin and Android TV don't show it.
- Doesn't change any Jellyfin files: the script is added while the page is being served. No extra setup is needed in Docker.

Requires Jellyfin 12.2 or newer. Tested on 12.2 and 12.4.

## Install

1. In Jellyfin, go to **Dashboard → Plugins** and add this plugin repository:

   ```text
   https://raw.githubusercontent.com/RealMarijn/jellyfin-recent-searches/main/manifest.json
   ```

2. Install **Recent Searches** from the catalog and restart Jellyfin.
3. Reload the page (`Ctrl+Shift+R`), or close and reopen the app.

You can change how many searches are kept in the plugin's settings. The default is 10 per user.

## Build

Needs the .NET 10 SDK.

```bash
dotnet build Jellyfin.Plugin.RecentSearches -c Release
```

To install your own build, put `Jellyfin.Plugin.RecentSearches.dll` in a folder called `Recent Searches_1.0.0.0` inside Jellyfin's `plugins` folder and restart. The user Jellyfin runs as must own that folder: **Jellyfin won't start if it can't write there.**

## Release

1. Raise `Version` in the `.csproj` and build.
2. Zip the dll and attach the zip to a new GitHub release.
3. Add the version to the top of `versions` in `manifest.json`, with the zip's URL and MD5 checksum.

## License

[GPL-3.0](LICENSE)
