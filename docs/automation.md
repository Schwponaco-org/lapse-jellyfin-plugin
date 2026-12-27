# Automation

Everything here is off until you turn it on.

## New items and schedules

- **New items**: a library can sync whatever is added to it. That includes a subtitle that turns up later, from Bazarr, from Jellyfin's own search or copied in by hand.
- **Schedules**: a library can be synced every day or week at a time you pick.
- **What a run does**: sync, convert, or both. It can also translate the result or add a readable copy.
- **When it's done**: a run can post a summary to ntfy or a Discord webhook.

Automatic runs skip subtitles that are synced and haven't changed. They also leave the tracks inside videos alone, since those are usually right.

There's also a **Sync subtitles** task under Jellyfin's Scheduled Tasks. It syncs every library you turned on, and has no schedule until you give it one.

## Radarr and Sonarr

Turn on the webhook in LAPSE, copy its URL, and add it in Radarr or Sonarr as a Webhook connection. Imports are synced once Jellyfin has scanned them. It works even if the apps see your media under different paths.

## Bazarr

1. Turn on the webhook in LAPSE.
2. In Bazarr, open Settings > Subtitles and turn on Custom Post-Processing.
3. Use this command, with your own server address and token. LAPSE's settings page shows the whole line ready to copy.

```
curl -fsS -H "Content-Type: text/plain" --data-binary {{episode}} "http://jellyfin:8096/Lapse/Webhook/Path?token=YOUR_TOKEN"
```

`{{episode}}` works for films too. The Bazarr container needs curl. You can turn off Bazarr's own subtitle synchronization, since LAPSE does it now.

## Extracting embedded subtitles every night

LAPSE can write the subtitle tracks inside your videos out as files. Turn it on under **Settings > Files**, tick the libraries and choose:

- **Languages**: `en`, `eng` and `English` all work. Empty means all of them.
- **Which tracks**: forced, full, or both.
- **Skip a track when there's already a subtitle file in that language**: on by default.
- **PGS as .sup**: off by default.

It runs at 02:00 as **Extract embedded subtitles** under Scheduled Tasks. **Save and run now** starts it straight away. Files get names like `Movie.eng.forced.stream8.srt`, and the video isn't changed.
