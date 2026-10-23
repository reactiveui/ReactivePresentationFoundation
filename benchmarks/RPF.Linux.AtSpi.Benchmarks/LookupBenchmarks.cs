// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Accessibility;

namespace RPF.Linux.AtSpi.Benchmarks;

/// <summary>The lookups a request makes before it touches a node: text stretches, interface names, paths and states.</summary>
[MemoryDiagnoser]
public class LookupBenchmarks
{
    /// <summary>Text to segment.</summary>
    private const string Text = "One two three. Four five six.\nSeven eight nine ten. Eleven twelve.";

    /// <summary>An offset inside the second sentence's first word run.</summary>
    private const int WordOffset = 20;

    /// <summary>An offset inside the first sentence.</summary>
    private const int SentenceOffset = 5;

    /// <summary>Gets a node path as a request carries it.</summary>
    private static ReadOnlySpan<byte> Path => "/org/a11y/atspi/accessible/1048577"u8;

    /// <summary>Gets an interface name as a request carries it.</summary>
    private static ReadOnlySpan<byte> LateInterface => "org.a11y.atspi.Application"u8;

    /// <summary>Gets an interface name that is asked often.</summary>
    private static ReadOnlySpan<byte> EarlyInterface => "org.a11y.atspi.Accessible"u8;

    /// <summary>Finds the word at an offset.</summary>
    /// <returns>The end of the word.</returns>
    [Benchmark]
    public int WordAtOffset() => TextSegmenter.At(Text, WordOffset, TextGranularity.Word).End;

    /// <summary>Finds the sentence after an offset.</summary>
    /// <returns>The end of the sentence.</returns>
    [Benchmark]
    public int SentenceAfterOffset() => TextSegmenter.After(Text, SentenceOffset, TextGranularity.Sentence).End;

    /// <summary>Finds an interface asked often, which is first in the table.</summary>
    /// <returns>The name length.</returns>
    [Benchmark]
    public int FindEarlyInterface() => AtSpiInterfaceTable.Find(EarlyInterface)!.Name.Length;

    /// <summary>Finds an interface asked rarely, which is last in the table.</summary>
    /// <returns>The name length.</returns>
    [Benchmark]
    public int FindLateInterface() => AtSpiInterfaceTable.Find(LateInterface)!.Name.Length;

    /// <summary>Reads the node id out of an object path.</summary>
    /// <returns>The id.</returns>
    [Benchmark]
    public uint ParsePath() => AtSpiPaths.TryParse(Path, out _, out var id) ? id : 0;

    /// <summary>Turns a neutral state set into the AT-SPI one.</summary>
    /// <returns>The AT-SPI bits.</returns>
    [Benchmark]
    public ulong MapStates() => AtSpiStateMap.ToAtSpi(AccessibleStates.Enabled | AccessibleStates.Showing | AccessibleStates.Checked | AccessibleStates.Focusable);
}
