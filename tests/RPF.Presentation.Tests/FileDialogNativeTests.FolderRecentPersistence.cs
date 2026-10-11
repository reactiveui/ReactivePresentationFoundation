// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.IO;
using System.Windows.Threading;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>The XBEL bookmark element name.</summary>
    private const string BookmarkElement = "bookmark";

    /// <summary>Enables the controlled real-process launch identity check.</summary>
    private const string RecentIdentityTestVariable = "RPF_GTK_RECENT_IDENTITY_TESTS";

    /// <summary>Seeds the isolated default database before GTK creates its recent manager.</summary>
    /// <param name="dataDirectory">The validated, initially empty XDG data directory.</param>
    private static void SeedFolderRecentPersistence(string dataDirectory) =>
        SeedRecent(Path.Combine(dataDirectory, "recently-used.xbel"), new Uri(dataDirectory).AbsoluteUri);

    /// <summary>Checks that accepted folder history reaches disk after the chooser has closed.</summary>
    /// <param name="dataDirectory">The validated isolated XDG data directory.</param>
    /// <returns>The assertion task, which can be awaited after the GTK thread exits.</returns>
    private static async Task VerifyFolderRecentPersistence(string dataDirectory)
    {
        const int OwnerBlockMilliseconds = 2300;
        var root = Directory.CreateTempSubdirectory("rpf-recent-persistence-");
        var originalDirectory = Environment.CurrentDirectory;
        try
        {
            if (Environment.GetEnvironmentVariable("RPF_GTK_RECENT_CHANGED_CWD") == "1")
            {
                Environment.CurrentDirectory = root.FullName;
            }

            var enabled = Directory.CreateDirectory(Path.Combine(root.FullName, "enabled")).FullName;
            var disabled = Directory.CreateDirectory(Path.Combine(root.FullName, "disabled")).FullName;
            var vetoed = Directory.CreateDirectory(Path.Combine(root.FullName, "vetoed")).FullName;
            var file = Path.Combine(dataDirectory, "recently-used.xbel");
            var sentinel = new Uri(dataDirectory).AbsoluteUri;

            var accepted = SelectFolderForPersistence(root.FullName, enabled, addToRecent: true, veto: false);

            // Simulate application work that blocks the owner thread after the dialog returns.
            using var blocked = new ManualResetEventSlim();
            _ = blocked.Wait(TimeSpan.FromMilliseconds(OwnerBlockMilliseconds));

            // This frame pumps only RPF work. The test never calls a GLib iteration API.
            var afterAccepted = ObservePersistedBookmarks(file);
            var launchCommand = Environment.GetEnvironmentVariable(RecentIdentityTestVariable) == "1"
                ? ReadRecentLaunchCommand(file, new Uri(enabled).AbsoluteUri)
                : null;
            var acceptedAgain = SelectFolderForPersistence(root.FullName, enabled, addToRecent: true, veto: false);
            var rejectedByOption = SelectFolderForPersistence(root.FullName, disabled, addToRecent: false, veto: false);
            var rejectedByHandler = SelectFolderForPersistence(root.FullName, vetoed, addToRecent: true, veto: true);
            var afterRejections = ObservePersistedBookmarks(file);
            var existingCheck = VerifyExistingRecentBookmark(dataDirectory, file, sentinel);

            await Assert.That(accepted.Result).IsTrue();
            await Assert.That(accepted.Selected).IsEqualTo(enabled);
            await Assert.That(BookmarkCount(afterAccepted, new Uri(enabled).AbsoluteUri)).IsEqualTo(1);
            await Assert.That(BookmarkCount(afterAccepted, sentinel)).IsEqualTo(1);
            if (Environment.GetEnvironmentVariable(RecentIdentityTestVariable) == "1")
            {
                await VerifyRecentLaunchCommand(launchCommand);
            }

            await Assert.That(acceptedAgain.Result).IsTrue();
            await Assert.That(acceptedAgain.Selected).IsEqualTo(enabled);
            await Assert.That(rejectedByOption.Result).IsTrue();
            await Assert.That(rejectedByOption.Selected).IsEqualTo(disabled);
            await Assert.That(rejectedByHandler.Result).IsFalse();
            await Assert.That(rejectedByHandler.Vetoes).IsEqualTo(1);
            await existingCheck;
            await Assert.That(BookmarkCount(afterRejections, new Uri(enabled).AbsoluteUri)).IsEqualTo(1);
            await Assert.That(BookmarkCount(afterRejections, sentinel)).IsEqualTo(1);
            await Assert.That(BookmarkCount(afterRejections, new Uri(disabled).AbsoluteUri)).IsEqualTo(0);
            await Assert.That(BookmarkCount(afterRejections, new Uri(vetoed).AbsoluteUri)).IsEqualTo(0);
        }
        finally
        {
            Environment.CurrentDirectory = originalDirectory;
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks that disabled and vetoed choices do not alter an existing bookmark.</summary>
    /// <param name="directory">The previously recorded folder.</param>
    /// <param name="file">The isolated bookmark file.</param>
    /// <param name="uri">The recorded folder URI.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyExistingRecentBookmark(string directory, string file, string uri)
    {
        var before = ReadRecentBookmark(file, uri);
        var parent = Path.GetDirectoryName(directory)!;
        var disabled = SelectFolderForPersistence(parent, directory, addToRecent: false, veto: false);
        var vetoed = SelectFolderForPersistence(parent, directory, addToRecent: true, veto: true);
        _ = ObservePersistedBookmarks(file);
        var after = ReadRecentBookmark(file, uri);
        await Assert.That(disabled.Result).IsTrue();
        await Assert.That(disabled.Selected).IsEqualTo(directory);
        await Assert.That(vetoed.Result).IsFalse();
        await Assert.That(vetoed.Vetoes).IsEqualTo(1);
        await Assert.That(before).IsNotNull();
        await Assert.That(after).IsEqualTo(before);
    }

    /// <summary>Reads one complete persisted bookmark including its metadata.</summary>
    /// <param name="file">The isolated XBEL file.</param>
    /// <param name="uri">The bookmark URI.</param>
    /// <returns>The serialized bookmark, or null if absent.</returns>
    private static string? ReadRecentBookmark(string file, string uri)
    {
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var root = XDocument.Load(stream).Root;
        if (root is null)
        {
            return null;
        }

        foreach (var element in root.Elements(BookmarkElement))
        {
            if ((string?)element.Attribute("href") == uri)
            {
                return element.ToString(SaveOptions.DisableFormatting);
            }
        }

        return null;
    }

    /// <summary>Checks the persisted command and the controlled native invocation.</summary>
    /// <param name="launchCommand">The command read from the recent-item database.</param>
    /// <returns>The assertion task.</returns>
    private static async Task VerifyRecentLaunchCommand(string? launchCommand)
    {
        await Assert.That(launchCommand).IsNotNull();
        await Assert.That(launchCommand!).Contains(Environment.ProcessPath!);
        await Assert.That(launchCommand!).Contains(Environment.GetCommandLineArgs()[0]);
        await Assert.That(launchCommand!.Contains("--treenode-filter", StringComparison.Ordinal)).IsFalse();
        var rawEntry = Environment.GetEnvironmentVariable("RPF_GTK_RECENT_RAW_ENTRY");
        if (!string.IsNullOrEmpty(rawEntry))
        {
            var rawArguments = (await File.ReadAllTextAsync("/proc/self/cmdline")).Split('\0');
            await Assert.That(rawArguments).Contains(rawEntry);
        }

        if (Environment.GetEnvironmentVariable("RPF_GTK_RECENT_EXPECT_EXEC") != "1")
        {
            return;
        }

        await Assert.That(launchCommand!).Contains("--roll-forward");
    }

    /// <summary>Selects a folder in the native chooser, optionally vetoing acceptance.</summary>
    /// <param name="root">The initial folder.</param>
    /// <param name="path">The child folder to select.</param>
    /// <param name="addToRecent">Whether history is enabled for this dialog.</param>
    /// <param name="veto">Whether the acceptance handler vetoes the selection.</param>
    /// <param name="onAccepted">An optional acceptance-time scheduling hook for controlled race tests.</param>
    /// <returns>The dialog result, returned selection, and number of vetoes.</returns>
    private static (bool? Result, string Selected, int Vetoes) SelectFolderForPersistence(string root, string path, bool addToRecent, bool veto, Action? onAccepted = null)
    {
        var dialog = new OpenFolderDialog { InitialDirectory = root, AddToRecent = addToRecent };
        var vetoes = 0;
        dialog.FolderOk += (_, args) =>
        {
            onAccepted?.Invoke();
            if (addToRecent && Environment.GetEnvironmentVariable(RecentIdentityTestVariable) == "1")
            {
                WaitForRecentLaunchIdentity();
            }

            if (!veto)
            {
                return;
            }

            vetoes++;
            args.Cancel = true;
        };
        var prepared = false;
        var result = Drive(() => dialog.ShowDialog(), (window, message, tick) =>
        {
            if (message || tick < SelectionTick)
            {
                return;
            }

            if (vetoes != 0)
            {
                NativeMethods.Respond(window, Cancel);
                return;
            }

            if (FindFolderNameEntry(window) == 0)
            {
                return;
            }

            if (!prepared)
            {
                _ = Call("SetFileName", window, path);
                prepared = SelectedNames(window).Contains(path, StringComparer.Ordinal);
                return;
            }

            if (!SelectedNames(window).Contains(path, StringComparer.Ordinal))
            {
                return;
            }

            ClickFolderSelect(window);
        });
        return (result, dialog.FolderName, vetoes);
    }

    /// <summary>Waits for the real optional process discovery before accepting a test selection.</summary>
    private static void WaitForRecentLaunchIdentity()
    {
        const int TimeoutSeconds = 5;
        const int PollMilliseconds = 10;
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkRecentFolders", throwOnError: true)!;
        var field = type.GetField("LaunchPreparation", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)!;
        var preparation = field.GetValue(null)!;
        var get = preparation.GetType().GetMethod("TryGet", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        var started = Stopwatch.GetTimestamp();
        while (get.Invoke(preparation, null) is null)
        {
            if (Stopwatch.GetElapsedTime(started) >= TimeSpan.FromSeconds(TimeoutSeconds))
            {
                throw new TimeoutException("Recent launch identity was not prepared for this test process.");
            }

            Thread.Sleep(PollMilliseconds);
        }
    }

    /// <summary>Reads the persisted registration command from the isolated bookmark file.</summary>
    /// <param name="file">The isolated XBEL file.</param>
    /// <param name="uri">The accepted folder URI.</param>
    /// <returns>The registered command, when present.</returns>
    private static string? ReadRecentLaunchCommand(string file, string uri)
    {
        XNamespace bookmarkNamespace = "http://www.freedesktop.org/standards/desktop-bookmarks";
        using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var root = XDocument.Load(stream).Root;
        if (root is null)
        {
            return null;
        }

        foreach (var bookmark in root.Elements(BookmarkElement))
        {
            if ((string?)bookmark.Attribute("href") != uri)
            {
                continue;
            }

            using var applications = bookmark.Descendants(bookmarkNamespace + "application").GetEnumerator();
            return applications.MoveNext() ? (string?)applications.Current.Attribute("exec") : null;
        }

        return null;
    }

    /// <summary>Waits a bounded time using the RPF dispatcher and reads the on-disk XBEL independently.</summary>
    /// <param name="file">The isolated recent-items database.</param>
    /// <returns>The final list of bookmark URIs.</returns>
    private static string[] ObservePersistedBookmarks(string file)
    {
        const int ObservationMilliseconds = 4000;
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(TickMilliseconds) };
        var started = Stopwatch.GetTimestamp();
        timer.Tick += (_, _) =>
        {
            if (Stopwatch.GetElapsedTime(started).TotalMilliseconds < ObservationMilliseconds)
            {
                return;
            }

            frame.Continue = false;
        };
        try
        {
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }

        try
        {
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            var bookmarks = new List<string>();
            var root = XDocument.Load(stream).Root;
            if (root is not null)
            {
                foreach (var element in root.Elements(BookmarkElement))
                {
                    var uri = (string?)element.Attribute("href");
                    if (uri is not null)
                    {
                        bookmarks.Add(uri);
                    }
                }
            }

            return bookmarks.ToArray();
        }
        catch (Exception exception) when (exception is IOException or XmlException)
        {
            return [];
        }
    }

    /// <summary>Counts a URI in the independently read bookmark file.</summary>
    /// <param name="bookmarks">The persisted bookmark URIs.</param>
    /// <param name="uri">The expected URI.</param>
    /// <returns>The number of matching entries.</returns>
    private static int BookmarkCount(string[] bookmarks, string uri)
    {
        var count = 0;
        foreach (var value in bookmarks)
        {
            if (string.Equals(value, uri, StringComparison.Ordinal))
            {
                count++;
            }
        }

        return count;
    }
}
