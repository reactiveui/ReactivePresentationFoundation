// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using Microsoft.Win32;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordering of chooser and shared hidden-file preferences.</summary>
public sealed class GtkHiddenPreferenceTests
{
    /// <summary>Restoration preserves later observable shared changes and later chooser choices.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RestorationUsesPreferenceObservedAtLastChooserChange()
    {
        var type = typeof(OpenFolderDialog).Assembly.GetType("Microsoft.Win32.GtkHiddenPreference", throwOnError: true)!;
        var method = type.GetMethod("ShouldRestore", BindingFlags.Static | BindingFlags.NonPublic)!;
        var shouldRestore = method.CreateDelegate<Func<bool, bool?, bool, bool, bool>>();
        await Assert.That(shouldRestore(false, null, false, false)).IsTrue();
        await Assert.That(shouldRestore(false, null, true, false)).IsTrue();
        await Assert.That(shouldRestore(true, false, true, false)).IsTrue();
        await Assert.That(shouldRestore(true, true, false, false)).IsTrue();
        await Assert.That(shouldRestore(true, false, false, false)).IsFalse();
        await Assert.That(shouldRestore(true, true, true, false)).IsFalse();
        await Assert.That(shouldRestore(true, null, true, false)).IsFalse();
        await Assert.That(shouldRestore(true, false, false, true)).IsTrue();
        await Assert.That(shouldRestore(true, null, true, true)).IsTrue();
    }
}
