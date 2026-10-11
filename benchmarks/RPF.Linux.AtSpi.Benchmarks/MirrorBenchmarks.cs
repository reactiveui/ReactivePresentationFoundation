// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Presentation.Automation;

namespace RPF.Linux.AtSpi.Benchmarks;

/// <summary>Reading peers into the mirror and refreshing a changed node.</summary>
[MemoryDiagnoser]
public class MirrorBenchmarks : IPeerRootSource, IDisposable
{
    /// <summary>The title of the window and the name of the application.</summary>
    private const string Title = "Benchmark";

    /// <summary>The window the mirror follows.</summary>
    private Window _window = null!;

    /// <summary>The button the read benchmarks use.</summary>
    private Button _button = null!;

    /// <summary>The text box the read benchmarks use.</summary>
    private TextBox _textBox = null!;

    /// <summary>The mirror.</summary>
    private TreeMirror _mirror = null!;

    /// <summary>The node table.</summary>
    private NodeStore _store = null!;

    /// <summary>The node of the button.</summary>
    private NodeData _buttonNode;

    /// <summary>The node of the text box.</summary>
    private NodeData _textBoxNode;

    /// <summary>The surroundings used for reads.</summary>
    private ReadContext _context;

    /// <summary>Builds a window of a button and a text box, and a mirror of it.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var panel = new StackPanel();
        _button = new Button { Content = "Save" };
        _textBox = new TextBox { Text = "Hello world. Second sentence." };
        _ = panel.Children.Add(_button);
        _ = panel.Children.Add(_textBox);
        _window = new Window { Title = Title, Content = panel };
        _store = new(null);
        _mirror = new(_store, Dispatcher.CurrentDispatcher, this, new AccessibilityOptions());
        _mirror.Start(Title);
        var window = _store.At(NodeStore.RootSlot).Children[0];
        _buttonNode = _store.At(_store.At(window).Children[0]);
        _textBoxNode = _store.At(_store.At(window).Children[1]);
        _context = new(0, 0, 0, 0);
    }

    /// <inheritdoc/>
    public void CollectRoots(List<AutomationPeer> roots) => roots.Add(UIElementAutomationPeer.CreatePeerForElement(_window)!);

    /// <summary>Stops following the peers. BenchmarkDotNet calls this after the last run.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Reads an unchanged button and finds nothing to report.</summary>
    /// <returns>The kinds of change found.</returns>
    [Benchmark]
    public uint ReadUnchangedButton() => ReadAndApply(_buttonNode.Peer!, ref _buttonNode);

    /// <summary>Reads an unchanged text box and finds nothing to report.</summary>
    /// <returns>The kinds of change found.</returns>
    [Benchmark]
    public uint ReadUnchangedTextBox() => ReadAndApply(_textBoxNode.Peer!, ref _textBoxNode);

    /// <summary>Changes the text box, applies the queued refresh and reports it.</summary>
    /// <returns>The length of the text.</returns>
    [Benchmark]
    public int ChangeTextAndRefresh()
    {
        _textBox.Text = _textBox.Text.Length > 5 ? "Hi" : "Hello world. Second sentence.";
        _mirror.ProcessPending();
        return _textBox.Text.Length;
    }

    /// <summary>Queues a change for the text box and applies it, without changing the control, so only the mirror's own work is measured.</summary>
    /// <returns>The number of nodes.</returns>
    [Benchmark]
    public int RefreshQueuedNode()
    {
        _mirror.PeerInvalidated(_textBoxNode.Peer!, AutomationPeerInvalidation.Data);
        _mirror.ProcessPending();
        return _store.Count;
    }

    /// <summary>Releases the mirror.</summary>
    /// <param name="disposing">Whether this was called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _mirror?.Dispose();
    }

    /// <summary>Reads a peer and applies the result to a node.</summary>
    /// <param name="peer">The peer.</param>
    /// <param name="node">The node.</param>
    /// <returns>The kinds of change.</returns>
    private uint ReadAndApply(AutomationPeer peer, ref NodeData node)
    {
        var fresh = default(NodeData);
        _ = PeerReader.Read(peer, in _context, ref fresh);
        return (uint)PeerReader.Apply(ref node, ref fresh).Kinds;
    }
}
