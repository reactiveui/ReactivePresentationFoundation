// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;

namespace RPF.Presentation.Tests;

/// <summary>Exercises real GTK chooser windows on an isolated Linux display.</summary>
public sealed partial class FileDialogNativeTests
{
    /// <summary>Checks a real keyboard edit after the final selected row was toggled off.</summary>
    /// <param name="dataDirectory">The isolated recent-history directory.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderClearedName(string dataDirectory)
    {
        var root = Directory.CreateTempSubdirectory("rpf-folder-cleared-name-");
        try
        {
            foreach (var option in new[]
            {
                (Record: true, Veto: false, Cancel: false), (Record: false, Veto: false, Cancel: false),
                (Record: true, Veto: true, Cancel: false), (Record: true, Veto: false, Cancel: true),
            })
            {
                var parent = root.CreateSubdirectory($"{option.Record}-{option.Veto}-{option.Cancel}");
                await VerifyFolderClearedNameCase(dataDirectory, parent, option);
            }
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    /// <summary>Checks that an edited empty name selects the current folder without restoring the old child.</summary>
    /// <param name="dataDirectory">The history directory.</param>
    /// <param name="parent">The native browse directory.</param>
    /// <param name="option">The transaction options.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyFolderClearedNameCase(string dataDirectory, DirectoryInfo parent, (bool Record, bool Veto, bool Cancel) option)
    {
        var paths = new List<string>();
        foreach (var name in new[] { "a 日本語 100%", "b unselected", "c third" })
        {
            paths.Add(parent.CreateSubdirectory(name).FullName);
        }

        var driver = new EmptySelectionDriver(parent.FullName, paths[0], option, clearName: true);
        var result = Drive(() => driver.Dialog.ShowDialog(), driver.Step, EmptySelectionMaximumTicks);
        await Assert.That(driver.Focused).IsTrue();
        await Assert.That(driver.Input).IsTrue();
        await Assert.That(driver.SelectionObserved).IsTrue();
        await Assert.That(driver.EmptyObserved).IsTrue();
        await Assert.That(driver.EmptyEntry).IsEqualTo(Path.GetFileName(paths[0]));
        await Assert.That(driver.ClearInput).IsTrue();
        await Assert.That(driver.ClearObserved).IsTrue();
        await VerifyClearedNameTransaction(driver, result, parent.FullName, option);
        await VerifyClearedNameHistory(dataDirectory, parent.FullName, paths, option.Record && !option.Veto && !option.Cancel);
    }

    /// <summary>Checks the current-folder transaction after the empty edit.</summary>
    /// <param name="driver">The native observations.</param>
    /// <param name="result">The dialog result.</param>
    /// <param name="parent">The current browse directory.</param>
    /// <param name="option">The transaction options.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyClearedNameTransaction(EmptySelectionDriver driver, bool? result, string parent, (bool Record, bool Veto, bool Cancel) option)
    {
        await Assert.That(result).IsEqualTo(!option.Veto && !option.Cancel);
        await Assert.That(driver.Events).IsEqualTo(option.Cancel ? 0 : 1);
        string[] expected = [parent];
        await Assert.That(driver.Dialog.FolderNames).IsEquivalentTo(option.Veto || option.Cancel ? ["previous"] : expected);
        await Assert.That(driver.Observed).IsEquivalentTo(option.Cancel ? [] : expected);
    }

    /// <summary>Checks that history contains only the accepted current folder.</summary>
    /// <param name="dataDirectory">The history directory.</param>
    /// <param name="parent">The accepted current directory.</param>
    /// <param name="paths">The unselected children.</param>
    /// <param name="record">Whether the accepted directory should enter history.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifyClearedNameHistory(string dataDirectory, string parent, List<string> paths, bool record)
    {
        var file = Path.Combine(dataDirectory, "recently-used.xbel");
        _ = WaitForRecentItem(NativeMethods.DefaultRecentManager(), new Uri(Path.Combine(parent, "absent")).AbsoluteUri, expectItem: false);
        _ = ObservePersistedBookmarks(file);
        await Assert.That(RecentApplicationCount(file, new Uri(parent).AbsoluteUri)).IsEqualTo(record ? "1" : null);
        foreach (var path in paths)
        {
            await Assert.That(RecentApplicationCount(file, new Uri(path).AbsoluteUri)).IsNull();
        }
    }

    /// <summary>Clears the focused entry with actual keyboard transitions.</summary>
    /// <param name="window">The native dialog.</param>
    /// <returns>Whether all requested input was submitted.</returns>
    private static bool SendEntryClearKeys(nint window)
    {
        const nuint control = 0xffe3;
        const nuint letterA = 0x61;
        const nuint backspace = 0xff08;
        var down = SendChooserKey(window, control, pressed: true);
        var selected = false;
        var released = false;
        try
        {
            selected = down && SendChooserKey(window, letterA);
        }
        finally
        {
            released = SendChooserKey(window, control, pressed: false);
        }

        return selected && released && SendChooserKey(window, backspace);
    }
}
