// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;
using RPF.Presentation.Automation;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>
/// Tracks the bytes the hot paths allocate. Each test runs a path many times after a warm-up and divides the thread's allocated bytes by the
/// number of runs, so a path that starts allocating again fails here before it shows up as a stutter in a screen reader.
/// </summary>
[NotInParallel]
public sealed class AllocationTests
{
    /// <summary>How many times a path runs inside the measured window.</summary>
    private const int Runs = 2_000;

    /// <summary>The most bytes a queued change may cost: the dispatcher operation that schedules the batch is about 170 bytes and is shared by every change in the batch.</summary>
    private const int BatchPostLimit = 256;

    /// <summary>The number of buttons in the window the build test mirrors.</summary>
    private const int BuildButtons = 200;

    /// <summary>How many times the build test builds the mirror.</summary>
    private const int BuildRuns = 20;

    /// <summary>The most bytes a node may cost to build: a 192 byte node record, a 32 byte peer child list and a dictionary entry, with some headroom.</summary>
    private const int BytesPerNodeLimit = 450;

    /// <summary>An offset inside the second word run of the sample text.</summary>
    private const int WordOffset = 17;

    /// <summary>An offset inside the first sentence of the sample text.</summary>
    private const int SentenceOffset = 5;

    /// <summary>The size of the array the control measurement allocates.</summary>
    private const int ControlBytes = 100;

    /// <summary>Text, action, path, interface and state lookups allocate nothing.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task LookupsAllocateNothing()
    {
        const string Text = "One two three. Four five six.\nSeven eight.";
        var path = "/org/a11y/atspi/accessible/1048577"u8.ToArray();
        var name = "org.a11y.atspi.Action"u8.ToArray();
        const AccessibleActions Offered = AccessibleActions.Toggle | AccessibleActions.Select;
        var sink = 0;
        var perRun = BytesPerRun(() =>
        {
            sink += TextSegmenter.At(Text, WordOffset, TextGranularity.Word).End;
            sink += TextSegmenter.After(Text, SentenceOffset, TextGranularity.Sentence).End;
            sink += AccessibleActionTable.At(Offered, 1) == AccessibleActions.Select ? 1 : 0;
            sink += AccessibleActionTable.NameOf(AccessibleActions.Click).Length;
            sink += AtSpiPaths.TryParse(path, out _, out var id) ? (int)id : 0;
            sink += AtSpiInterfaceTable.Find(name)!.Name.Length;
            sink += (int)AtSpiStateMap.ToAtSpi(AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Checked);
        });
        await Assert.That(perRun).IsEqualTo(0L);
        await Assert.That(sink).IsNotEqualTo(0);
    }

    /// <summary>The measurement itself notices an allocation, so a zero elsewhere means something.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TheMeasurementSeesAnAllocation()
    {
        var sink = 0;
        var perRun = BytesPerRun(() => sink += new byte[ControlBytes].Length);
        await Assert.That(perRun).IsGreaterThanOrEqualTo(ControlBytes);
        await Assert.That(sink).IsNotEqualTo(0);
    }

    /// <summary>Reading a peer that has not changed, and finding that nothing changed, allocates nothing, for every kind of control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadingUnchangedControlsAllocatesNothing()
    {
        using var ui = await UiThread.StartAsync();
        var perControl = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var results = new Dictionary<AutomationControlType, long>();
            foreach (var type in new[] { AutomationControlType.Button, AutomationControlType.CheckBox, AutomationControlType.Edit, AutomationControlType.Slider, AutomationControlType.Window })
            {
                results[type] = BytesReading(fixture, type);
            }

            return results;
        });
        foreach (var entry in perControl)
        {
            await Assert.That(entry.Value).IsEqualTo(0L).Because($"reading a {entry.Key} should not allocate");
        }
    }

    /// <summary>Queuing a change for a node allocates nothing, and applying it costs only the one dispatcher post that schedules each batch.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InvalidatingAndRefreshingAllocateNothingBeyondTheBatchPost()
    {
        using var ui = await UiThread.StartAsync();
        var bytes = await ui.InvokeAsync(static () =>
        {
            using var fixture = MirrorFixture.Create();
            var peer = fixture.Store.At(fixture.Find(AutomationControlType.Edit)).Peer!;
            var invalidate = BytesPerRun(() => fixture.Mirror.PeerInvalidated(peer, AutomationPeerInvalidation.Data));
            var cycle = BytesPerRun(() =>
            {
                fixture.Mirror.PeerInvalidated(peer, AutomationPeerInvalidation.Data);
                fixture.Mirror.ProcessPending();
            });
            return (Invalidate: invalidate, Cycle: cycle);
        });
        await Assert.That(bytes.Invalidate).IsEqualTo(0L);
        await Assert.That(bytes.Cycle).IsLessThanOrEqualTo(BatchPostLimit);
    }

    /// <summary>Building a mirror costs about one node record, one child list entry and one lookup entry per control, and nothing grows by copying.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task BuildingAMirrorStaysNearTheSizeOfItsNodes()
    {
        using var ui = await UiThread.StartAsync();
        var perNode = await ui.InvokeAsync(static () =>
        {
            var panel = new StackPanel();
            for (var index = 0; index < BuildButtons; index++)
            {
                _ = panel.Children.Add(new Button { Content = "Save" });
            }

            var roots = new WindowRoots(new() { Title = "Build", Content = panel });
            var dispatcher = Dispatcher.CurrentDispatcher;
            return BytesPerRun(
                () =>
                {
                    var store = new NodeStore(null);
                    using var mirror = new TreeMirror(store, dispatcher, roots, new());
                    mirror.Start("Build");
                },
                BuildRuns) / BuildButtons;
        });
        await Assert.That(perNode).IsLessThanOrEqualTo(BytesPerNodeLimit);
    }

    /// <summary>Measures the bytes a read of one control allocates.</summary>
    /// <param name="fixture">The mirrored window.</param>
    /// <param name="type">The control type to read.</param>
    /// <returns>The bytes allocated per read.</returns>
    private static long BytesReading(MirrorFixture fixture, AutomationControlType type)
    {
        var node = fixture.Store.At(fixture.Find(type));
        var peer = node.Peer!;
        var context = new ReadContext(0, 0, 0, 0);
        return BytesPerRun(() =>
        {
            var fresh = default(NodeData);
            _ = PeerReader.Read(peer, in context, ref fresh);
            _ = PeerReader.Apply(ref node, ref fresh);
        });
    }

    /// <summary>Measures the bytes a delegate allocates per run on the current thread, after a warm-up.</summary>
    /// <param name="work">The work.</param>
    /// <returns>The bytes allocated per run, rounded down.</returns>
    private static long BytesPerRun(Action work) => BytesPerRun(work, Runs);

    /// <summary>Measures the bytes a delegate allocates per run on the current thread, after a warm-up.</summary>
    /// <param name="work">The work.</param>
    /// <param name="runs">How many times the work runs, both for the warm-up and for the measurement.</param>
    /// <returns>The bytes allocated per run, rounded down.</returns>
    private static long BytesPerRun(Action work, int runs)
    {
        for (var warm = 0; warm < runs; warm++)
        {
            work();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var run = 0; run < runs; run++)
        {
            work();
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / runs;
    }

    /// <summary>Gives a mirror one window as the top of the tree.</summary>
    private sealed class WindowRoots : IPeerRootSource
    {
        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>Initializes a new instance of the <see cref="WindowRoots"/> class.</summary>
        /// <param name="window">The window.</param>
        internal WindowRoots(Window window) => _window = window;

        /// <inheritdoc/>
        public void CollectRoots(List<AutomationPeer> roots) => roots.Add(UIElementAutomationPeer.CreatePeerForElement(_window)!);
    }
}
