// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi.Benchmarks;

/// <summary>Building a whole mirror of a window. No other mirror watches the window, so nothing else reacts while it builds.</summary>
[MemoryDiagnoser]
public class BuildBenchmarks : IPeerRootSource
{
    /// <summary>The title of the window and the name of the application.</summary>
    private const string Title = "Benchmark";

    /// <summary>The window the mirror is built from.</summary>
    private Window _window = null!;

    /// <summary>Gets or sets the number of buttons in the window.</summary>
    [Params(10, 100, 1000)]
    public int Controls { get; set; }

    /// <summary>Builds a window of buttons.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var panel = new StackPanel();
        for (var index = 0; index < Controls; index++)
        {
            _ = panel.Children.Add(new Button { Content = "Save" });
        }

        _window = new() { Title = Title, Content = panel };
    }

    /// <inheritdoc/>
    public void CollectRoots(List<AutomationPeer> roots) => roots.Add(UIElementAutomationPeer.CreatePeerForElement(_window)!);

    /// <summary>Builds a whole mirror of the window and releases it.</summary>
    /// <returns>The number of nodes.</returns>
    [Benchmark]
    public int BuildWholeMirror()
    {
        var store = new NodeStore(null);
        using var mirror = new TreeMirror(store, Dispatcher.CurrentDispatcher, this, new());
        mirror.Start(Title);
        return store.Count;
    }
}
