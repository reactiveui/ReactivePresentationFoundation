// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xml.Linq;

namespace RPF.Platform.Linux.Tests;

/// <summary>Verifies that recent files are written to <c>recently-used.xbel</c> as the desktop bookmark specification describes it.</summary>
public sealed class RecentlyUsedXbelTests
{
    /// <summary>The name of the application of the checks.</summary>
    private const string AppName = "viewer";

    /// <summary>The command line of the application of the checks.</summary>
    private const string ViewerExec = "/opt/viewer";

    /// <summary>The name of the list file.</summary>
    private const string ListName = "recently-used.xbel";

    /// <summary>The name of the bookmark element.</summary>
    private const string BookmarkName = "bookmark";

    /// <summary>The name of the application element.</summary>
    private const string ApplicationName = "application";

    /// <summary>The attribute for an application's use count.</summary>
    private const string CountAttribute = "count";

    /// <summary>The time of the checks as a bookmark writes it.</summary>
    private const string Stamp = "2026-03-04T05:06:07Z";

    /// <summary>The name of the first file of the checks.</summary>
    private const string FirstFile = "a.txt";

    /// <summary>The home folder of the checks.</summary>
    private const string Home = "/home/u";

    /// <summary>The number of applications that opened the same file.</summary>
    private const int TwoApplications = 2;

    /// <summary>The namespace of the application list.</summary>
    private static readonly XNamespace Bookmark = "http://www.freedesktop.org/standards/desktop-bookmarks";

    /// <summary>The time the checks use.</summary>
    private static readonly DateTimeOffset Moment = new(2026, 3, 4, 5, 6, 7, TimeSpan.Zero);

    /// <summary>Adding a file writes a bookmark with its URI, times, application and a use count of one.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingAFileWritesABookmark()
    {
        using TemporaryFolder folder = new();
        var list = Path.Combine(folder.Path, "share", ListName);
        var file = Path.Combine(folder.Path, "my file.txt");
        new RecentlyUsedXbel(list, AppName, ViewerExec, new FixedTimeProvider(Moment)).Add(file);

        var root = XDocument.Load(list).Root!;
        var bookmarks = BookmarksOf(root);
        var applications = ApplicationsOf(bookmarks[0]);
        await Assert.That(bookmarks.Count).IsEqualTo(1);
        await Assert.That((string?)bookmarks[0].Attribute("href")).IsEqualTo(new Uri(file).AbsoluteUri);
        await Assert.That((string?)bookmarks[0].Attribute("added")).IsEqualTo(Stamp);
        await Assert.That((string?)bookmarks[0].Attribute("visited")).IsEqualTo(Stamp);
        await Assert.That(applications.Count).IsEqualTo(1);
        await Assert.That((string?)applications[0].Attribute("name")).IsEqualTo(AppName);
        await Assert.That((string?)applications[0].Attribute("exec")).IsEqualTo($"'{ViewerExec}'");
        await Assert.That((string?)applications[0].Attribute(CountAttribute)).IsEqualTo("1");
        await Assert.That((string?)root.Attribute("version")).IsEqualTo("1.0");
    }

    /// <summary>Adding a file again counts another use and updates the times instead of listing it twice.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddingAgainCountsAnotherUse()
    {
        using TemporaryFolder folder = new();
        var list = Path.Combine(folder.Path, ListName);
        var clock = new FixedTimeProvider(Moment);
        RecentlyUsedXbel xbel = new(list, AppName, ViewerExec, clock);
        var file = Path.Combine(folder.Path, FirstFile);
        xbel.Add(file);
        clock.Advance(TimeSpan.FromHours(1));
        xbel.Add(file);

        var bookmarks = BookmarksOf(XDocument.Load(list).Root!);
        await Assert.That(bookmarks.Count).IsEqualTo(1);
        await Assert.That((string?)ApplicationsOf(bookmarks[0])[0].Attribute(CountAttribute)).IsEqualTo("2");
        await Assert.That((string?)bookmarks[0].Attribute("added")).IsEqualTo(Stamp);
        await Assert.That((string?)bookmarks[0].Attribute("visited")).IsEqualTo("2026-03-04T06:06:07Z");
    }

    /// <summary>A second application adds its own application entry to the bookmark, and a second file adds a second bookmark.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OtherApplicationsAndFilesAreKept()
    {
        using TemporaryFolder folder = new();
        var list = Path.Combine(folder.Path, ListName);
        var file = Path.Combine(folder.Path, FirstFile);
        new RecentlyUsedXbel(list, AppName, ViewerExec, new FixedTimeProvider(Moment)).Add(file);
        RecentlyUsedXbel editor = new(list, "editor", "/opt/editor", new FixedTimeProvider(Moment));
        editor.Add(file);
        editor.Add(Path.Combine(folder.Path, "b.txt"));

        var bookmarks = BookmarksOf(XDocument.Load(list).Root!);
        await Assert.That(bookmarks.Count).IsEqualTo(TwoApplications);
        await Assert.That(ApplicationsOf(bookmarks[0]).Count).IsEqualTo(TwoApplications);
    }

    /// <summary>A list that is not valid XML is replaced instead of blocking every later addition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BrokenListIsReplaced()
    {
        using TemporaryFolder folder = new();
        var list = Path.Combine(folder.Path, ListName);
        await File.WriteAllTextAsync(list, "<xbel><bookmark");
        new RecentlyUsedXbel(list, AppName, ViewerExec, new FixedTimeProvider(Moment)).Add(Path.Combine(folder.Path, FirstFile));
        await Assert.That(BookmarksOf(XDocument.Load(list).Root!).Count).IsEqualTo(1);
    }

    /// <summary>Updating a bookmark leaves unrelated namespaced metadata and comments intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RewritePreservesUnrelatedMetadata()
    {
        using TemporaryFolder folder = new();
        var list = Path.Combine(folder.Path, ListName);
        var file = Path.Combine(folder.Path, FirstFile);
        var store = new RecentlyUsedXbel(list, AppName, ViewerExec, new FixedTimeProvider(Moment));
        store.Add(file);

        var seeded = XDocument.Load(list);
        var root = seeded.Root!;
        XNamespace custom = "urn:other-application";
        root.Add(new XElement(custom + "private", new XAttribute("favorite", true), "preserve me"));
        seeded.AddFirst(new XComment("leave this comment alone"));
        seeded.Save(list);
        store.Add(file);

        var updated = XDocument.Load(list);
        await Assert.That(updated.Root!.Element(custom + "private")?.Value).IsEqualTo("preserve me");
        await Assert.That(updated.FirstNode is XComment { Value: "leave this comment alone" }).IsTrue();
        await Assert.That((string?)ApplicationsOf(BookmarksOf(updated.Root!)[0])[0].Attribute(CountAttribute)).IsEqualTo("2");
    }

    /// <summary>The list is below XDG_DATA_HOME when it is set to an absolute path, and below the home folder otherwise.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultPathFollowsTheDataHome()
    {
        var fallback = Path.Combine(Home, ".local", "share", ListName);
        await Assert.That(RecentlyUsedXbel.DefaultPath(static _ => "/data", Home)).IsEqualTo(Path.Combine("/data", ListName));
        await Assert.That(RecentlyUsedXbel.DefaultPath(static _ => null, Home)).IsEqualTo(fallback);
        await Assert.That(RecentlyUsedXbel.DefaultPath(static _ => "relative", Home)).IsEqualTo(fallback);
    }

    /// <summary>Lists the bookmarks of a list.</summary>
    /// <param name="root">The root of the list.</param>
    /// <returns>The bookmarks.</returns>
    private static List<XElement> BookmarksOf(XElement root)
    {
        List<XElement> found = [];
        found.AddRange(root.Elements(BookmarkName));
        return found;
    }

    /// <summary>Lists the application entries of a bookmark.</summary>
    /// <param name="bookmark">The bookmark.</param>
    /// <returns>The application entries.</returns>
    private static List<XElement> ApplicationsOf(XElement bookmark)
    {
        List<XElement> found = [];
        found.AddRange(bookmark.Descendants(Bookmark + ApplicationName));
        return found;
    }

    /// <summary>A folder that exists for the length of a test.</summary>
    private sealed class TemporaryFolder : IDisposable
    {
        /// <summary>Initializes a new instance of the <see cref="TemporaryFolder"/> class and creates the folder.</summary>
        internal TemporaryFolder() => _ = Directory.CreateDirectory(Path);

        /// <summary>Gets the path of the folder.</summary>
        internal string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"rpf-xbel-{Guid.NewGuid():N}");

        /// <summary>Deletes the folder.</summary>
        public void Dispose() => Directory.Delete(Path, true);
    }
}
