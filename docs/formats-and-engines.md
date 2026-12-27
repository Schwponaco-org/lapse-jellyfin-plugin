# Formats and engines

## Subtitle formats

LAPSE reads and writes these, and each file is written back in the format it came in:

| Format | Files |
|---|---|
| Text | `.srt` `.ass` `.ssa` `.vtt` `.sbv` `.smi` `.sami` `.ttml` `.dfxp` `.itt` |
| MicroDVD, MPL2 and SubViewer 2 | `.sub` `.mpl2` |
| Pictures | `.sup` (PGS), `.idx` with its `.sub` (VobSub) |

- **Pictures** can be synced and shifted, but not converted, translated or restyled.
- **MicroDVD** counts frames instead of time. LAPSE gets the frame rate from the video or the file, and you can set it by hand in the engine's advanced settings.
- **TTML saved as `.xml`** can be picked in **Subtitle to subtitle**. It's left out of the other lists, because most `.xml` files next to a video are metadata.
- **`.stl` and `.scc`** can't be shown by Jellyfin, so the plugin leaves them out. Use [LAPSE in the browser](https://schwponaco.org/lapse/) or the [Docker image](https://github.com/Schwponaco-org/lapse#docker) for those.

alass and ffsubsync only read `.srt`, `.ass`, `.ssa` and `.vtt`. The plugin converts other text formats to `.srt` for them.

## Text encoding

A subtitle keeps the encoding it came in. To get everything in one encoding, set **Write every result in one encoding** in LAPSE's advanced settings.

From LAPSE 2.6.0, old Western European, Central European and Cyrillic files are read with the right letters. Old Chinese, Japanese and Korean encodings aren't recognised and come out wrong, so convert those to UTF-8 first.

## Engines

- **LAPSE** is the one to use. It works out if a subtitle is early, drifting or cut differently, and says how sure it is.
- **alass** times sections of the file separately. Linux and Windows on x86-64.
- **ffsubsync** shifts the whole file and can fix the frame rate. Linux, Windows and macOS.

alass and ffsubsync don't say how sure they are, so their answers are always written. There's a [benchmark](https://github.com/Schwponaco-org/lapse/blob/main/docs/benchmarks.md) of all three.

## Which LAPSE version you need

The newest one is best, and the plugin can keep it up to date. If you stay on an older one, the engine card says when a setting needs a newer build.

| Version | Adds |
|---|---|
| 2.2.3 | One process for a whole bulk run, which is faster |
| 2.3.0 | Moving subtitles from another copy, and whisper |
| 2.5.0 | Shifting formats other than `.srt`, `.vtt`, `.ass` and `.ssa`, `.itt` files, and Alpine |
| 2.5.1 | A limit on how many threads it uses |
| 2.6.0 | Old encodings read correctly, and quantized and large whisper models |
| 2.6.1 | Better at files with cuts or advert breaks. Uses the audio when a track inside the video gives no sure answer |

## Where LAPSE runs

Linux and macOS on Intel and ARM, Windows on x86-64, and the official Jellyfin Docker image. Linux outside Docker needs glibc 2.35 or newer (Ubuntu 22.04, or Debian 12). On Alpine the plugin installs a build made for it.
