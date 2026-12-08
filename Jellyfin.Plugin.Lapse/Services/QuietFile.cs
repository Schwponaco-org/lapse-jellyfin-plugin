// LAPSE Jellyfin Plugin
// Copyright (C) 2026 Rasmus Stisen Jensen (rs-jensen)
// Licensed under GPL v3 - see LICENSE for details

using System;
using System.IO;

namespace Jellyfin.Plugin.Lapse.Services;

/// <summary>
/// Tidying up after the real work. A file that won't go away is a stray file, not a reason
/// to fail what already happened or to bury the error that got us here.
/// </summary>
internal static class QuietFile
{
    /// <summary>
    /// Deletes a file if it's there. Returns whether it was deleted.
    /// </summary>
    public static bool TryDelete(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
                return true;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // left where it is, that's fine
        }

        return false;
    }

    /// <summary>
    /// Deletes a subtitle we wrote, and the copied pictures that go with it when it's a VobSub.
    /// </summary>
    public static bool TryDeleteSubtitle(string path)
    {
        if (!TryDelete(path))
        {
            return false;
        }

        if (IsVobSub(path))
        {
            TryDelete(Path.ChangeExtension(path, ".sub"));
        }

        return true;
    }

    /// <summary>
    /// Says whether a path is the .idx half of a VobSub.
    /// </summary>
    public static bool IsVobSub(string path)
    {
        return string.Equals(Path.GetExtension(path), ".idx", StringComparison.OrdinalIgnoreCase);
    }
}
