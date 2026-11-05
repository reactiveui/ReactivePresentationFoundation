// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace HttpResourceDictionaryRpf;

/// <summary>Checks the cached navigation-type opt-out switch in a fresh process per test.</summary>
public sealed class NavigationPolicySwitchTests
{
    /// <summary>The process-local compatibility switch being measured.</summary>
    private const string SwitchName = "Switch.System.Windows.Markup.OptOutOfNavigationTypeRestrictiveXamlBlock";

    /// <summary>Checks the unset switch filters a MediaElement from a remote resource grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public Task DefaultNavigationPolicy() => AssertPolicy(null, null, 0);

    /// <summary>Checks opting out before first use allows a MediaElement in a remote resource grid.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public Task OptOutBeforeFirstUse() => AssertPolicy(true, null, 1);

    /// <summary>Checks a false first-use decision stays cached after the switch becomes true.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public Task FalseThenTrueRemainsRestricted() => AssertPolicy(false, true, 0);

    /// <summary>Checks a true first-use decision stays cached after the switch becomes false.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Explicit]
    public Task TrueThenFalseRemainsOptedOut() => AssertPolicy(true, false, 1);

    /// <summary>Sets the initial switch, loads a remote resource, optionally changes the switch and loads again.</summary>
    /// <param name="initial">The initial setting, or null to leave it unset.</param>
    /// <param name="changed">The optional setting after first use.</param>
    /// <param name="expectedChildren">The expected number of instantiated MediaElement children.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task AssertPolicy(bool? initial, bool? changed, int expectedChildren)
    {
        await Assert.That(AppContext.TryGetSwitch(SwitchName, out _)).IsFalse();
        if (initial.HasValue)
        {
            AppContext.SetSwitch(SwitchName, initial.Value);
        }

        RuntimeHelpers.RunClassConstructor(typeof(Application).TypeHandle);
        await using var server = new DictionaryServer { RootMode = "page", RootSource = "../dict/navigation-policy.xaml" };
        await AssertPage(server, expectedChildren);
        if (!changed.HasValue)
        {
            await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/roots/root.xaml,/dict/navigation-policy.xaml");
            return;
        }

        AppContext.SetSwitch(SwitchName, changed.Value);
        await Assert.That(AppContext.TryGetSwitch(SwitchName, out bool current) && current == changed.Value).IsTrue();
        await AssertPage(server, expectedChildren);
        await Assert.That(string.Join(",", server.Requests)).IsEqualTo("/roots/root.xaml,/dict/navigation-policy.xaml,/roots/root.xaml,/dict/navigation-policy.xaml");
    }

    /// <summary>Checks the actual PageContent root and its imported resource grid.</summary>
    /// <param name="server">The loopback server.</param>
    /// <param name="expectedChildren">The expected number of MediaElement children.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    private static async Task AssertPage(DictionaryServer server, int expectedChildren)
    {
        var page = new PageContent { Source = new(server.BaseUri, "/roots/root.xaml") }.GetPageRoot(false);
        await Assert.That(page).IsNotNull();
        await Assert.That(page.Resources["navigation"]).IsTypeOf<Grid>();
        var grid = (Grid)page.Resources["navigation"];
        await Assert.That(grid.Children.Count).IsEqualTo(expectedChildren);
        if (expectedChildren == 0)
        {
            return;
        }

        await Assert.That(grid.Children[0]).IsTypeOf<MediaElement>();
    }
}
