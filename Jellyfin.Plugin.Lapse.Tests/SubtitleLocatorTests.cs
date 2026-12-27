// LAPSE Jellyfin Plugin
// Copyright (C) 2026 Rasmus Stisen Jensen (rs-jensen)
// Licensed under GPL v3 - see LICENSE for details

using System.Reflection;
using Jellyfin.Plugin.Lapse.Data;
using Jellyfin.Plugin.Lapse.Services;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.Persistence;
using MediaBrowser.Model.Entities;
using Xunit;

namespace Jellyfin.Plugin.Lapse.Tests;

/// <summary>
/// Finding an item's subtitles on disk and in Jellyfin's own record of it. The record
/// comes from a stand-in for Jellyfin's media source manager, the files from a real
/// folder laid out the way libraries are.
/// </summary>
public class SubtitleLocatorTests
{
    public SubtitleLocatorTests()
    {
        _ = TestHost.Plugin;
        BaseItem.MediaSourceManager = StreamsProxy.Create();
    }

    private static Movie Item(string path, params MediaStream[] streams)
    {
        var item = new Movie { Id = Guid.NewGuid(), Path = path };
        StreamsProxy.Streams[item.Id] = streams.ToList();
        return item;
    }

    private static string Touch(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "1\n00:00:01,000 --> 00:00:02,000\nHi\n");
        return path;
    }

    [Fact]
    public void AnEpisodeGetsItsOwnSubtitlesAndNotTheSeasons()
    {
        var season = TestHost.NewFolder();
        Touch(Path.Combine(season, "Show S01E01.mkv"));
        Touch(Path.Combine(season, "Show S01E02.mkv"));

        var own = Touch(Path.Combine(season, "Show.S01E01.en.srt"));
        Touch(Path.Combine(season, "Show S01E02.en.srt"));
        Touch(Path.Combine(season, "English.srt"));
        Touch(Path.Combine(season, "Show S01E01.en.srt.lapse-tmp.srt"));
        var inSubs = Touch(Path.Combine(season, "Subs", "Show S01E01.da.srt"));
        Touch(Path.Combine(season, "Subs", "Show S01E02.da.srt"));
        var inOwnFolder = Touch(Path.Combine(season, "Show S01E01", "Subtitles", "whatever.srt"));
        var looseInOwnFolder = Touch(Path.Combine(season, "Show S01E01", "forced.srt"));

        var item = Item(Path.Combine(season, "Show S01E01.mkv"));
        var found = new SubtitleLocator().GetExternalSubtitles(item).Select(s => s.Path).ToList();

        Assert.Equal(
            new[] { own, inSubs, inOwnFolder, looseInOwnFolder }.OrderBy(p => p, StringComparer.Ordinal),
            found.OrderBy(p => p, StringComparer.Ordinal));
    }

    [Fact]
    public void ALoneVideoTakesWhateverSubtitleIsBesideIt()
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, "Film.mkv"));
        var loose = Touch(Path.Combine(folder, "English.srt"));
        Touch(Path.Combine(folder, "Film.nfo"));

        var found = new SubtitleLocator().GetExternalSubtitles(Item(Path.Combine(folder, "Film.mkv")));

        Assert.Equal(new[] { loose }, found.Select(s => s.Path));
        Assert.True(found[0].Supported);
        Assert.Equal("srt", found[0].Format);
    }

    [Fact]
    public void TracksJellyfinKnowsAreListedOnceAndEmbeddedOnesAsWell()
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, "Film.mkv"));
        var external = Touch(Path.Combine(folder, "Film.en.srt"));

        var item = Item(
            Path.Combine(folder, "Film.mkv"),
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 0, Path = external, Language = "eng", IsExternal = true },
            new MediaStream { Type = MediaStreamType.Audio, Index = 1 },
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 2, Codec = "subrip", Language = "dan" },
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 3, Codec = "hdmv_pgs_subtitle", Language = "swe" });

        var found = new SubtitleLocator().GetExternalSubtitles(item);

        Assert.Equal(3, found.Count);
        Assert.Equal("eng (Film.en.srt)", found[0].DisplayName);
        Assert.Equal("embedded://2", found[1].Path);
        Assert.True(found[1].IsEmbedded);
        Assert.True(found[1].Supported);
        Assert.Equal("embedded://3", found[2].Path);
        Assert.False(found[2].Supported);
    }

    [Fact]
    public void ThePicturesOfAVobSubAreNotASubtitleOfTheirOwn()
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, "Film.mkv"));
        var index = Touch(Path.Combine(folder, "Film.en.idx"));
        var pictures = Touch(Path.Combine(folder, "Film.en.sub"));
        var microDvd = Touch(Path.Combine(folder, "Film.da.sub"));

        var item = Item(
            Path.Combine(folder, "Film.mkv"),
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 0, Path = pictures, IsExternal = true });
        var found = new SubtitleLocator().GetExternalSubtitles(item).Select(s => s.Path);

        Assert.Equal(new[] { microDvd, index }, found.OrderBy(p => p, StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("Show - 1", "Show - 10")]
    [InlineData("Movie", "Movie 2")]
    public void ASubtitleGoesToTheVideoItIsNamedAfter(string first, string second)
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, first + ".mkv"));
        Touch(Path.Combine(folder, second + ".mkv"));
        var firstSub = Touch(Path.Combine(folder, first + ".en.srt"));
        var secondSub = Touch(Path.Combine(folder, second + ".en.srt"));
        var locator = new SubtitleLocator();

        Assert.Equal(new[] { firstSub }, locator.GetExternalSubtitles(Item(Path.Combine(folder, first + ".mkv"))).Select(s => s.Path));
        Assert.Equal(new[] { secondSub }, locator.GetExternalSubtitles(Item(Path.Combine(folder, second + ".mkv"))).Select(s => s.Path));
    }

    [Theory]
    [InlineData(".mkv", ".mp4")]
    [InlineData(".m2ts", ".m2ts")]
    public void AnEpisodeInAnotherContainerKeepsItsSubtitles(string firstType, string secondType)
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, "Show S01E01" + firstType));
        Touch(Path.Combine(folder, "Show S01E02" + secondType));
        var first = Touch(Path.Combine(folder, "Show S01E01.en.srt"));
        var second = Touch(Path.Combine(folder, "Show S01E02.en.srt"));
        var locator = new SubtitleLocator();

        Assert.Equal(new[] { first }, locator.GetExternalSubtitles(Item(Path.Combine(folder, "Show S01E01" + firstType))).Select(s => s.Path));
        Assert.Equal(new[] { second }, locator.GetExternalSubtitles(Item(Path.Combine(folder, "Show S01E02" + secondType))).Select(s => s.Path));
    }

    [Fact]
    public void ASubtitleDeletedSinceTheLastScanIsNotOffered()
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, "Film.mkv"));
        var gone = Path.Combine(folder, "Film.en.srt");

        var item = Item(
            Path.Combine(folder, "Film.mkv"),
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 0, Path = gone, Language = "eng", IsExternal = true });

        Assert.Empty(new SubtitleLocator().GetExternalSubtitles(item));
    }

    [Fact]
    public void AFileWrittenAfterTheFirstLookIsFoundOnTheNext()
    {
        var folder = TestHost.NewFolder();
        Touch(Path.Combine(folder, "Film.mkv"));
        var locator = new SubtitleLocator();
        var item = Item(Path.Combine(folder, "Film.mkv"));

        Assert.Empty(locator.GetExternalSubtitles(item));

        var added = Touch(Path.Combine(folder, "Film.en.shifted.srt"));

        // The folder's own write time moved, so the remembered listing is not used.
        Directory.SetLastWriteTimeUtc(folder, DateTime.UtcNow.AddSeconds(5));
        Assert.Equal(new[] { added }, locator.GetExternalSubtitles(item).Select(s => s.Path));
    }

    [Fact]
    public async Task OnlySubtitlesWrittenSinceTheLastSyncCountAsNew()
    {
        var folder = TestHost.NewFolder();
        var video = Touch(Path.Combine(folder, "Film.mkv"));
        var english = Touch(Path.Combine(folder, "Film.en.srt"));
        var sidecar = Touch(Path.Combine(folder, "Film.en.shifted.srt"));
        var danish = Touch(Path.Combine(folder, "Film.da.srt"));
        var started = DateTime.UtcNow.AddMinutes(-10);

        var item = Item(
            video,
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 0, Path = english, IsExternal = true },
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 1, Path = sidecar, IsExternal = true },
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 2, Path = danish, IsExternal = true },
            new MediaStream { Type = MediaStreamType.Subtitle, Index = 3, Codec = "subrip" });

        // Never synced: everything but LAPSE's own sidecar, and nothing from before the server started.
        Assert.Equal(new[] { english, danish }, AutoSyncHostedService.NewSubtitles(item, null, started));
        Assert.Empty(AutoSyncHostedService.NewSubtitles(item, null, DateTime.UtcNow.AddMinutes(1)));

        // English synced, Danish judged unsure in the same run so only the item's sync time covers it.
        var record = new MovieSyncRecord { ItemId = item.Id, LastSyncUtc = DateTime.UtcNow.AddSeconds(5) };
        record.SyncedSubtitles.Add(new SubtitleSyncRecord { Path = english, LastSyncUtc = DateTime.UtcNow, FileWriteUtc = File.GetLastWriteTimeUtc(english) });
        Assert.Empty(AutoSyncHostedService.NewSubtitles(item, record, started));

        // Then Bazarr or Jellyfin puts a different Danish one in its place.
        File.SetLastWriteTimeUtc(danish, DateTime.UtcNow.AddMinutes(1));
        Assert.Equal(new[] { danish }, AutoSyncHostedService.NewSubtitles(item, record, started));

        // A shift by hand is our own write, not a new subtitle.
        await SubtitleFileLock.WriteTextAsync(danish, "1\n00:00:02,000 --> 00:00:03,000\nHej\n");
        Assert.Equal(new[] { english }, AutoSyncHostedService.NewSubtitles(item, null, started));
    }

    /// <summary>
    /// Answers GetMediaStreams from a table and everything else with nothing.
    /// </summary>
    public class StreamsProxy : DispatchProxy
    {
        public static Dictionary<Guid, List<MediaStream>> Streams { get; } = new();

        public static IMediaSourceManager Create() => Create<IMediaSourceManager, StreamsProxy>();

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            if (targetMethod is null)
            {
                return null;
            }

            if (targetMethod.Name == nameof(IMediaSourceManager.GetMediaStreams))
            {
                var id = args?[0] switch
                {
                    MediaStreamQuery query => query.ItemId,
                    Guid guid => guid,
                    _ => Guid.Empty
                };

                return Streams.TryGetValue(id, out var streams) ? new List<MediaStream>(streams) : new List<MediaStream>();
            }

            return targetMethod.ReturnType.IsValueType && targetMethod.ReturnType != typeof(void)
                ? Activator.CreateInstance(targetMethod.ReturnType)
                : null;
        }
    }
}
