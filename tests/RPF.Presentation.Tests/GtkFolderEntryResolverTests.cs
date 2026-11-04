// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using Microsoft.Win32;
using TUnit.Assertions.Enums;

namespace RPF.Presentation.Tests;

/// <summary>Tests resolution of GTK folder-name entries.</summary>
public sealed class GtkFolderEntryResolverTests
{
    /// <summary>A relative folder name.</summary>
    private const string Child = "child";

    /// <summary>Relative names require a chooser folder instead of the process working directory.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RelativeNamesRequireCurrentFolder()
    {
        var resolve = Resolver();
        var folder = Path.GetFullPath("chooser-folder");
        await Assert.That(resolve(Child, null, false)).IsEmpty();
        await Assert.That(resolve(Child, string.Empty, false)).IsEmpty();
        await Assert.That(resolve(Child, folder, false)).IsEquivalentTo([Path.Combine(folder, Child)], CollectionOrdering.Matching);
        await Assert.That(resolve("..", folder, false)).IsEquivalentTo([Path.GetFullPath("..", folder)], CollectionOrdering.Matching);
    }

    /// <summary>Absolute names remain usable without a current folder.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AbsoluteNamesDoNotRequireCurrentFolder()
    {
        var resolve = Resolver();
        var first = Path.GetFullPath("first");
        var second = Path.GetFullPath("second");
        await Assert.That(resolve(first, null, false)).IsEquivalentTo([first], CollectionOrdering.Matching);
        await Assert.That(resolve($"\"{first}\" \"{second}\"", null, true)).IsEquivalentTo([first, second], CollectionOrdering.Matching);
    }

    /// <summary>Multiple names resolve atomically and respect the single-selection mode.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QuotedNamesRespectSelectionModeAndAvailableBase()
    {
        var resolve = Resolver();
        var first = Path.GetFullPath("first");
        var folder = Path.GetFullPath("chooser-folder");
        var text = $"\"{first}\" \"{Child}\"";
        await Assert.That(resolve(text, null, true)).IsEmpty();
        await Assert.That(resolve(text, null, false)).IsEquivalentTo([first], CollectionOrdering.Matching);
        await Assert.That(resolve(text, folder, true)).IsEquivalentTo([first, Path.Combine(folder, Child)], CollectionOrdering.Matching);
    }

    /// <summary>Obtains the internal resolver without exposing a public API.</summary>
    /// <returns>The resolver delegate.</returns>
    private static Func<string, string?, bool, List<string>> Resolver() =>
        typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkFolderEntryResolver", throwOnError: true)!
            .GetMethod("Resolve", BindingFlags.NonPublic | BindingFlags.Static)!.CreateDelegate<Func<string, string?, bool, List<string>>>();
}
