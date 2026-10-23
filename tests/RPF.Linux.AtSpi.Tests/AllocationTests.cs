// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility;
using RPF.Accessibility.Mirror;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>
/// Tracks the bytes the hot paths allocate. Each test runs a path many times after a warm-up and divides the thread's allocated bytes by the
/// number of runs, so a path that starts allocating again fails here before it shows up as a stutter in a screen reader.
/// </summary>
public sealed class AllocationTests
{
    /// <summary>How many times a path runs inside the measured window.</summary>
    private const int Runs = 2_000;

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
    private static long BytesPerRun(Action work)
    {
        for (var warm = 0; warm < Runs; warm++)
        {
            work();
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var run = 0; run < Runs; run++)
        {
            work();
        }

        return (GC.GetAllocatedBytesForCurrentThread() - before) / Runs;
    }
}
