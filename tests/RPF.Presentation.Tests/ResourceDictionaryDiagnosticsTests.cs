// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Diagnostics;

namespace RPF.Presentation.Tests;

/// <summary>Verifies <see cref="ResourceDictionaryDiagnostics"/> is inert without a diagnostics tool.</summary>
public sealed class ResourceDictionaryDiagnosticsTests
{
    /// <summary>Without a tool attached every query is empty.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueriesAreEmptyWithoutDiagnostics()
    {
        var dictionary = new ResourceDictionary();

        await Assert.That(Count(ResourceDictionaryDiagnostics.ThemedResourceDictionaries)).IsEqualTo(0);
        await Assert.That(Count(ResourceDictionaryDiagnostics.GenericResourceDictionaries)).IsEqualTo(0);
        await Assert.That(Count(ResourceDictionaryDiagnostics.GetResourceDictionariesForSource(new("a.xaml", UriKind.Relative)))).IsEqualTo(0);
        await Assert.That(Count(ResourceDictionaryDiagnostics.GetFrameworkElementOwners(dictionary))).IsEqualTo(0);
        await Assert.That(Count(ResourceDictionaryDiagnostics.GetFrameworkContentElementOwners(dictionary))).IsEqualTo(0);
        await Assert.That(Count(ResourceDictionaryDiagnostics.GetApplicationOwners(dictionary))).IsEqualTo(0);
    }

    /// <summary>Counts the items.</summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="items">The items.</param>
    /// <returns>The count.</returns>
    private static int Count<T>(IEnumerable<T> items)
    {
        var count = 0;
        foreach (var unused in items)
        {
            count++;
        }

        return count;
    }
}
