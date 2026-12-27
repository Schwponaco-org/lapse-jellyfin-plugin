# Guide

The details that didn't fit in the [README](../README.md). For schedules, webhooks and nightly runs, see [Automation](automation.md). For file types and engines, see [Formats and engines](formats-and-engines.md).

- [In the player](#in-the-player)
- [In the dashboard](#in-the-dashboard)
- [When LAPSE is unsure](#when-lapse-is-unsure)
- [Where the result goes](#where-the-result-goes)
- [Moving subtitles from another copy](#moving-subtitles-from-another-copy)
- [Finding subtitles online](#finding-subtitles-online)
- [Asking the other engines too](#asking-the-other-engines-too)
- [Busy soundtracks and whisper](#busy-soundtracks-and-whisper)

## In the player

Open the CC button and pick **Subtitle tools**. The film keeps playing while the panel is open.

- The delay slider and nudge buttons move the subtitle live. They work on every text subtitle, ASS included.
- **Save to file** writes that delay into the subtitle, so it's right next time.
- You can also sync, switch subtitles, find one online and change how subtitles look.

Everyone can use the slider and change the look for their own account. The rest needs subtitle access. The panel is only in the web client for now.

Jellyfin's own **Edit subtitles** dialog also gets a Sync button and a status line for each subtitle file.

## In the dashboard

- **Overview** shows how much is synced and what was done recently. **Undo** puts a backup back, or deletes the file a sync added.
- **Sync status** lists every item in the libraries you turned on.
- **Bulk sync** runs a whole library or folder. **Undo run** takes back a whole run, for the last five. Files that changed since the run are left alone.
- **Subtitle to subtitle** lines up any two subtitle files.
- **Stop** ends a running job. Files that are already written stay.

## When LAPSE is unsure

LAPSE gives every answer a verdict:

| Verdict | Meaning | What happens |
|---|---|---|
| solid | The answer is clearly the best one. | It's written. |
| unsure | Probably right, but it's close. | It goes in a new file next to the original, for you to check. |
| nothing | No answer fits the audio. The subtitle is usually for another release or another film. | Same as unsure. Try finding another subtitle. |

You can change what happens to unsure answers under **Settings > Files**. The **Confidence threshold** is there too, under Advanced. The default is 8. Higher sends more to Review, and lower writes more, including a few wrong ones.

Unsure answers show up under **Review**. Each has a few times to check, and pressing one plays the video from there with the new subtitle on. **Keep** uses it, **Discard** deletes it. The item doesn't count as synced until you've picked.

**Very short subtitles**, like a forced track with five lines, are always treated as unsure, because there's too little to check against. **Sync to reference** against the full subtitle works better for those.

**Tracks from inside the video** are synced against the audio, since the copy in the video would only match itself.

**Cut files** get one offset per part, like `moved in 2 parts, 895 ms earlier then 4.9 s earlier`. A single offset can be up to 15 minutes either way, and a part of a cut file can be further out than that.

## Where the result goes

Set this under **Settings > Files**.

| Mode | What happens |
|---|---|
| Write a new file (default) | `Movie.en.srt` stays, and `Movie.en.shifted.srt` is written next to it. |
| Write a new file, keep a backup | The same, and an earlier result with that name is kept as `.bak`. |
| Overwrite, keep a backup | Replaces the subtitle and keeps the old one as `.bak`. |
| Overwrite, no backup | Replaces the subtitle and keeps nothing. |

If something else replaces a synced subtitle, such as Bazarr, it shows as not synced again.

With **Leave a subtitle alone when it is already in sync** on, a subtitle that's within 100 ms isn't rewritten. You can change the limit. Stretched files are always written.

## Moving subtitles from another copy

Say you have a subtitle that fits the TV recording, but you watch the Blu-ray. LAPSE can listen to both copies and move each line the way the speech around it moved. This usually beats a normal sync, and it works on short forced tracks too. It needs LAPSE 2.3.0.

Pick **Move subtitles from another copy** in the item menu. It lists other versions Jellyfin groups with the item, and the same film or episode in another library, matched by IMDb, TMDb or TVDb id.

The result is a new file named after this video, such as `Film - Bluray.en.forced.srt`. It never overwrites a subtitle that's already there.

## Finding subtitles online

This is experimental and uses your own OpenSubtitles account.

1. Make an API consumer at [opensubtitles.com](https://www.opensubtitles.com/consumers) to get a key.
2. Under **Settings > Integrations**, turn on fetching and fill in the key, your user name and password, and your languages, like `da, en`.
3. Press **Test the connection**. It also tells you how many downloads you have left today.

After that, **Find subtitles online** shows up in the item menu and the player. Pressing Sync on an item without a usable subtitle fetches one first. LAPSE looks for a match on the exact video file, then on the IMDb or TMDb id, then on the title.

## Asking the other engines too

This is experimental. When LAPSE is unsure, alass and ffsubsync can try as well. Each answer becomes its own subtitle track, such as `Movie.en.alass.srt`. Play the video, switch between them, and press **Keep this subtitle** in Subtitle tools on the one that fits. The others are deleted.

Turn it on under **Settings > Engines**. LAPSE has to be the default engine, and you need alass or ffsubsync installed. It's off for bulk runs unless you turn that on too. PGS and VobSub only get LAPSE's answer.

## Busy soundtracks and whisper

Music, crowds and shouting can sound like speech. If that throws LAPSE off, you can give it a [whisper.cpp](https://github.com/ggml-org/whisper.cpp) model, and it will only trust the places where whisper hears words. It needs LAPSE 2.3.0.

1. Put `whisper-cli` on the server. LAPSE doesn't come with it.
2. Download a model: `ggml-base.en.bin` for English, `ggml-base.bin` for anything else. Keep the file name, LAPSE reads it.
3. Set the path to the model in LAPSE's advanced settings. Set **whisper-cli program** too if it isn't on the PATH.

Quantized and large models need LAPSE 2.6.0. The first sync of a two hour film takes about two minutes more on a recent machine, and a lot longer on a small server. After that it's cached. If the model or program is missing, the engine card says so and syncs run without it.
