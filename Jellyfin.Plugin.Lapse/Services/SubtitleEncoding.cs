// LAPSE Jellyfin Plugin
// Copyright (C) 2026 Rasmus Stisen Jensen (rs-jensen)
// Licensed under GPL v3 - see LICENSE for details

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Jellyfin.Plugin.Lapse.Services;

/// <summary>
/// Reads subtitle files without assuming UTF-8.
///
/// Lots of subs aren't (Arabic is usually 1256, Russian 1251, Greek 1253, old Western
/// ones 1252, and Chinese, Japanese and Korean have their own). Reading those as UTF-8
/// silently turns letters into question marks, and the next write makes it permanent.
/// So: BOM if there is one, UTF-8 if the bytes are valid UTF-8, otherwise
/// guess the legacy code page that makes most sense. New files go out as UTF-8 without BOM,
/// files edited in place keep their encoding (<see cref="ReadDocumentAsync"/>).
/// </summary>
public static class SubtitleEncoding
{
    // Letters of the languages written in each Latin code page. They put different letters on the
    // same bytes, and it's the language that says which of them make sense together.
    private static readonly string[] Western =
    {
        "æøåéÆØÅÉ", "åäöéÅÄÖÉ", "äöüßÄÖÜ", "éèàçêâîôûëïùœÉÈÀÇÊÂÎÔÛËÏÙŒ", "áéíóúñüÁÉÍÓÚÑÜ", "àèéìòùÀÈÉÌÒÙ",
        "ãõáéíóúâêôçàÃÕÁÉÍÓÚÂÊÔÇÀ", "ëïéèöóËÏÉÈÖÓ", "áðéíóúýþæöÁÐÉÍÓÚÝÞÆÖ"
    };

    private static readonly string[] Turkish = { "çğıöşüâîÇĞİÖŞÜ" };

    private static readonly string[] Central =
    {
        "ąćęłńóśźżĄĆĘŁŃÓŚŹŻ", "áčďéěíňóřšťúůýžÁČĎÉĚÍŇÓŘŠŤÚŮÝŽ", "áäčďéíľňóôšťúýžÁÄČĎÉÍĽŇÓÔŠŤÚÝŽ",
        "áéíóöőúüűÁÉÍÓÖŐÚÜŰ", "čćđšžČĆĐŠŽ", "ăâîşţĂÂÎŞŢ"
    };

    // Code pages to try: the letters of its languages for a Latin one, otherwise the Unicode block
    // its text should land in if it's the right guess. The first one wins a tie.
    private static readonly (int CodePage, char RangeStart, char RangeEnd, string[]? Languages)[] Candidates =
    {
        (1252, '\0', '\0', Western),
        (1254, '\0', '\0', Turkish),
        (1250, '\0', '\0', Central),
        (28592, '\0', '\0', Central),
        (1255, '\u05D0', '\u05EA', null), // Hebrew, only the letters, the Cyrillic capitals land on the rest
        (1256, '\u0600', '\u06FF', null), // Arabic
        (1251, '\u0400', '\u04FF', null), // Cyrillic
        (1253, '\u0370', '\u03FF', null), // Greek
        (874, '\u0E00', '\u0E7F', null), // Thai
        (932, '\u3040', '\u9FFF', null), // Japanese (Shift_JIS), kana and kanji
        (949, '\uAC00', '\uD7A3', null), // Korean
        (54936, '\u4E00', '\u9FFF', null), // Chinese, GB18030 covers GBK
        (950, '\u4E00', '\u9FFF', null) // Traditional Chinese (Big5)
    };

    private static int _providerRegistered;

    /// <summary>
    /// Reads a subtitle file as text, working out its encoding first.
    /// </summary>
    public static async Task<string> ReadAllTextAsync(string path, CancellationToken cancellationToken = default)
    {
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return Decode(bytes);
    }

    /// <summary>
    /// Reads a subtitle file as lines, working out its encoding first.
    /// </summary>
    public static async Task<string[]> ReadAllLinesAsync(string path, CancellationToken cancellationToken = default)
    {
        var text = await ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
        return SplitLines(text);
    }

    /// <summary>
    /// Reads a file for editing in place, keeping its encoding, BOM and line endings so a
    /// shift only changes the numbers (some players choke on a quietly re-encoded file).
    /// </summary>
    public static async Task<SubtitleDocument> ReadDocumentAsync(string path, CancellationToken cancellationToken = default)
    {
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        var (text, encoding) = DecodeWithEncoding(bytes);

        var crlf = text.Contains("\r\n", StringComparison.Ordinal);
        var endsWithNewLine = text.EndsWith('\n') || text.EndsWith('\r');
        var lines = SplitLines(text);

        // a trailing newline splits into one empty line too many
        if (endsWithNewLine && lines.Length > 0)
        {
            Array.Resize(ref lines, lines.Length - 1);
        }

        return new SubtitleDocument(lines, encoding, crlf ? "\r\n" : "\n", endsWithNewLine);
    }

    /// <summary>
    /// Turns lines back into the bytes of a file shaped like the one they were read from.
    /// </summary>
    public static byte[] Encode(SubtitleDocument document, IReadOnlyList<string> lines)
    {
        var text = string.Join(document.NewLine, lines) + (document.EndsWithNewLine ? document.NewLine : string.Empty);
        var preamble = document.Encoding.GetPreamble();
        var body = document.Encoding.GetBytes(text);

        if (preamble.Length == 0)
        {
            return body;
        }

        var bytes = new byte[preamble.Length + body.Length];
        preamble.CopyTo(bytes, 0);
        body.CopyTo(bytes, preamble.Length);
        return bytes;
    }

    /// <summary>
    /// Splits text into lines on any of the three line ending conventions.
    /// </summary>
    public static string[] SplitLines(string text)
    {
        return text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
    }

    /// <summary>
    /// Gets what we write new files in: UTF-8 without BOM, which every player agrees on.
    /// </summary>
    public static UTF8Encoding Utf8NoBom { get; } = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>
    /// Turns subtitle file bytes into text.
    /// </summary>
    public static string Decode(byte[] bytes)
    {
        return DecodeWithEncoding(bytes).Text;
    }

    /// <summary>
    /// Turns bytes into text and says which encoding it was (with BOM if the file had one).
    /// </summary>
    public static (string Text, Encoding Encoding) DecodeWithEncoding(byte[] bytes)
    {
        if (bytes.Length == 0)
        {
            return (string.Empty, Utf8NoBom);
        }

        if (TryDecodeByteOrderMark(bytes) is { } fromBom)
        {
            return fromBom;
        }

        if (GuessUtf16(bytes) is { } utf16)
        {
            return (utf16.GetString(bytes), utf16);
        }

        // valid UTF-8 is basically never anything else, no guessing needed
        if (System.Text.Unicode.Utf8.IsValid(bytes))
        {
            return (Encoding.UTF8.GetString(bytes), Utf8NoBom);
        }

        return DecodeLegacy(bytes);
    }

    private static (string Text, Encoding Encoding)? TryDecodeByteOrderMark(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return (Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2), new UnicodeEncoding(bigEndian: false, byteOrderMark: true));
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return (Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2), new UnicodeEncoding(bigEndian: true, byteOrderMark: true));
        }

        return null;
    }

    // UTF-16 with no BOM. Text has no NULs in anything else, here the times and line breaks
    // put one in every other byte. Same limits as the engine.
    private static UnicodeEncoding? GuessUtf16(byte[] bytes)
    {
        var look = Math.Min(bytes.Length, 4096);
        var nulls = new int[2];

        for (var i = 0; i < look; i++)
        {
            if (bytes[i] == 0)
            {
                nulls[i % 2]++;
            }
        }

        var pairs = look / 2;
        if (pairs < 8)
        {
            return null;
        }

        return nulls[1] > pairs * 3 / 10 && nulls[0] <= pairs / 20 ? new UnicodeEncoding(bigEndian: false, byteOrderMark: false)
            : nulls[0] > pairs * 3 / 10 && nulls[1] <= pairs / 20 ? new UnicodeEncoding(bigEndian: true, byteOrderMark: false)
            : null;
    }

    private static (string Text, Encoding Encoding) DecodeLegacy(byte[] bytes)
    {
        EnsureCodePagesRegistered();

        string? best = null;
        Encoding? bestEncoding = null;
        var bestScore = double.MinValue;

        foreach (var (codePage, rangeStart, rangeEnd, languages) in Candidates)
        {
            Encoding encoding;
            try
            {
                encoding = Encoding.GetEncoding(codePage);
            }
            catch (ArgumentException)
            {
                // this platform doesn't carry that code page
                continue;
            }

            var text = encoding.GetString(bytes);
            var score = languages is null
                ? ScoreScript(text, rangeStart, rangeEnd)
                : languages.Max(letters => ScoreLatin(text, letters));

            if (score > bestScore)
            {
                bestScore = score;
                best = text;
                bestEncoding = encoding;
            }
        }

        // 1252 maps every byte, so we always end up with something
        return best is not null && bestEncoding is not null
            ? (best, bestEncoding)
            : (Encoding.Latin1.GetString(bytes), Encoding.Latin1);
    }

    // + for text inside the script's block, - for signs of a wrong guess: replacement chars,
    // control chars, a letter in the middle of a Latin word, a capital after a small letter
    private static double ScoreScript(string text, char rangeStart, char rangeEnd)
    {
        var points = 0;
        var counted = 0;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (SaysNothing(c))
            {
                continue;
            }

            var before = i > 0 ? text[i - 1] : ' ';
            var after = i + 1 < text.Length ? text[i + 1] : ' ';

            if (c == '\uFFFD' || char.IsControl(c))
            {
                points--;
            }
            else if (c >= rangeStart && c <= rangeEnd)
            {
                if (char.IsAsciiLetter(before) || char.IsAsciiLetter(after) || (char.IsUpper(c) && char.IsLower(before)))
                {
                    points--;
                }
                else if (before < 0x80 && after < 0x80)
                {
                    // on its own, any code page has a letter there
                    continue;
                }
                else
                {
                    points++;
                }
            }

            counted++;
        }

        return counted == 0 ? 0 : (double)points / counted;
    }

    // Accented letters sit among plain ones, and come from one language
    private static double ScoreLatin(string text, string letters)
    {
        var points = 0.0;
        var counted = 0;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (SaysNothing(c))
            {
                continue;
            }

            var before = i > 0 ? text[i - 1] : ' ';
            var after = i + 1 < text.Length ? text[i + 1] : ' ';
            var inWord = char.IsLetter(before) || char.IsLetter(after);

            if (char.IsLetter(c) && inWord)
            {
                points += !char.IsAsciiLetter(before) && !char.IsAsciiLetter(after) ? -1
                    : letters.Contains(c, StringComparison.Ordinal) ? 1
                    : -1.0 / 3;
            }
            else if (c is '¿' or '¡' && char.IsLetter(after))
            {
                points++;
            }
            else if (c == '\uFFFD' || char.IsControl(c) || (char.IsLetter(before) && char.IsLetter(after)))
            {
                points--;
            }
            else
            {
                continue;
            }

            counted++;
        }

        return counted == 0 ? 0 : points / counted;
    }

    // ASCII, dashes, quotes and CJK punctuation are the same in all the ones they're in
    private static bool SaysNothing(char c)
    {
        return c < 0x80
            || c is '\u00A0' or '«' or '»'
            || (c >= '\u2010' && c <= '\u203A')
            || (c >= '\u3000' && c <= '\u303F')
            || (c >= '\uFF01' && c <= '\uFF60');
    }

    private static void EnsureCodePagesRegistered()
    {
        // .NET only has Unicode and Latin-1 built in, the code pages need this provider
        if (Interlocked.Exchange(ref _providerRegistered, 1) == 0)
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }
    }
}

/// <summary>
/// A subtitle read for editing in place, with what's needed to write it back the same way.
/// </summary>
public sealed record SubtitleDocument(IReadOnlyList<string> Lines, Encoding Encoding, string NewLine, bool EndsWithNewLine);
