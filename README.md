<p align="center">
  <img src="Jellyfin.Plugin.Lapse/Configuration/LAPSE.png" alt="LAPSE" width="420">
</p>

# LAPSE for Jellyfin

Fixes subtitles that are early, late, or slowly drift away from the picture. LAPSE listens to the audio, finds where people talk, and moves the subtitle to match. It works in any language.

This is the Jellyfin plugin. The syncing is done by the [LAPSE engine](https://github.com/Schwponaco-org/lapse), a small program the plugin installs for you.

No Jellyfin? Try [LAPSE in the browser](https://schwponaco.org/lapse/), where your video never leaves your computer, or [lapse-tui](https://github.com/Schwponaco-org/lapse-tui) in the terminal.

## Install

You need Jellyfin 10.11.11 or newer. Jellyfin 12 works too.

1. In Jellyfin, open **Dashboard > Plugins > Repositories** and add:

   ```
   https://raw.githubusercontent.com/rs-jensen/lapse-jellyfin-plugin/main/manifest.json
   ```

2. Install LAPSE from the **Catalog** and restart Jellyfin.
3. Open **LAPSE** in the dashboard sidebar and press **Install** on the LAPSE engine.

## Use it

Open the three dot menu on a film or episode and pick **Sync subtitles**. That's it for most files.

The same menu also has:

| | |
|---|---|
| **Sync to reference** | Line subtitles up with one you know is right. Works on a whole series too. |
| **Move subtitles from another copy** | Reuse a subtitle that fits another version of the film. |
| **Shift subtitles** | Move a subtitle by hand. |
| **Convert subtitles** | Save as `.srt`, `.vtt`, `.ass` or `.ssa`. |
| **Extract embedded subtitles** | Save the tracks inside a video as files. It can also make the video again without them. |
| **Readable subtitles** | Make a copy with a dyslexia-friendly font and bigger text. |
| **Find subtitles online** | Get one from OpenSubtitles, once you've [set it up](docs/guide.md#finding-subtitles-online). |

**While you watch**, the CC button has **Subtitle tools**, where you can move the subtitle live and save it when it fits.

**For a whole library**, use **Bulk sync** in the LAPSE dashboard. LAPSE can also sync new items by itself, run on a schedule, and work with Radarr, Sonarr and Bazarr. See [Automation](docs/automation.md).

## Good to know

- **Your subtitles are safe.** By default LAPSE writes a new file and leaves the original alone. You can undo a sync from the dashboard. If you choose to overwrite without a backup, there's nothing to undo.
- **It tells you when it's unsure.** Those answers go to **Review** in the dashboard, where you can watch a few spots and keep or discard them.
- **Only admins see the menu at first.** Give others access under **Settings > Access**.

## More

- [Guide](docs/guide.md): the player, reviewing unsure results, where files go, OpenSubtitles and whisper
- [Automation](docs/automation.md): new items, schedules, Radarr, Sonarr, Bazarr and nightly extraction
- [Formats and engines](docs/formats-and-engines.md): file types, encodings, supported systems and engine versions

## Something wrong?

- **The menu entries are missing.** Check that you have access, then hard refresh the browser. The LAPSE dashboard shows a warning if the plugin can't reach the web client.
- **Every sync fails at once.** Check under **Settings > Engines** that LAPSE is installed.
- **LAPSE is unsure about a subtitle you know is right.** Use **Sync to reference** with a subtitle you trust, or turn on **Sync even when the engine is unsure** in the engine's settings.
- **OpenSubtitles doesn't work.** Press **Test the connection** under **Settings > Integrations**.
- **A webhook does nothing.** Its settings show the last call that came in.

Still stuck? [Open an issue](https://github.com/Schwponaco-org/lapse-jellyfin-plugin/issues).

## Build it yourself

You need the .NET 9 SDK.

```
dotnet build --configuration Release
dotnet test
```

## License and credits

GPL v3, see [LICENSE](LICENSE).

Made by Rasmus Stisen ([rs-jensen](https://github.com/rs-jensen)) and Carl Johan M. Bangsgaard ([cowmuncher](https://github.com/cowmuncher)) at [Schwponaco](https://github.com/Schwponaco-org).
