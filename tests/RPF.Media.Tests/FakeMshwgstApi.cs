// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using MS.Internal.Ink.GestureRecognition;

namespace RPF.Media.Tests;

/// <summary>A stand-in for the library of the Tablet PC gesture recognizer that records what it is asked and answers with what a test sets.</summary>
internal sealed class FakeMshwgstApi : IMshwgstApi
{
    /// <summary>The handle that the fake gives to the recognizer.</summary>
    internal const nint RecognizerHandle = 100;

    /// <summary>The handle that the fake gives to the context.</summary>
    internal const nint ContextHandle = 200;

    /// <summary>The handle of the first alternate; the next ones follow.</summary>
    internal const nint FirstAlternateHandle = 300;

    /// <summary>Gets or sets whether the library has <c>GetAlternateList</c>.</summary>
    public bool HasGetAlternateList { get; set; }

    /// <summary>Gets the log of the calls, as short names.</summary>
    internal List<string> Calls { get; } = [];

    /// <summary>Gets the ranges that were enabled by the last call.</summary>
    internal List<GestureCharacterRange> Ranges { get; } = [];

    /// <summary>Gets the properties of the packets of the strokes that were added.</summary>
    internal List<GesturePacketProperty[]> StrokeProperties { get; } = [];

    /// <summary>Gets the packets of the strokes that were added.</summary>
    internal List<int[]> StrokePackets { get; } = [];

    /// <summary>Gets the transforms of the strokes that were added.</summary>
    internal List<GestureTransform> Transforms { get; } = [];

    /// <summary>Gets the alternates that were destroyed.</summary>
    internal List<nint> DestroyedAlternates { get; } = [];

    /// <summary>Gets the gestures and levels that <c>GetAlternateList</c> answers with.</summary>
    internal List<(char Gesture, int Level)> Alternates { get; } = [];

    /// <summary>Gets or sets the address of the lattice that <c>GetLatticePtr</c> answers with.</summary>
    internal nint Lattice { get; set; }

    /// <summary>Gets or sets the HRESULT that <c>CreateRecognizer</c> answers with.</summary>
    internal int CreateRecognizerResult { get; set; }

    /// <summary>Gets or sets the HRESULT that <c>CreateContext</c> answers with.</summary>
    internal int CreateContextResult { get; set; }

    /// <summary>Gets or sets the HRESULT that <c>SetEnabledUnicodeRanges</c> answers with.</summary>
    internal int SetRangesResult { get; set; }

    /// <summary>Gets or sets the HRESULT that <c>AddStroke</c> answers with.</summary>
    internal int AddStrokeResult { get; set; }

    /// <summary>Gets or sets the HRESULT that <c>Process</c> answers with.</summary>
    internal int ProcessResult { get; set; }

    /// <inheritdoc />
    public int CreateRecognizer(in Guid classId, out nint recognizer)
    {
        Calls.Add("CreateRecognizer");
        recognizer = CreateRecognizerResult < 0 ? 0 : RecognizerHandle;
        return CreateRecognizerResult;
    }

    /// <inheritdoc />
    public int DestroyRecognizer(nint recognizer)
    {
        Calls.Add("DestroyRecognizer");
        return 0;
    }

    /// <inheritdoc />
    public int CreateContext(nint recognizer, out nint context)
    {
        Calls.Add("CreateContext");
        context = CreateContextResult < 0 ? 0 : ContextHandle;
        return CreateContextResult;
    }

    /// <inheritdoc />
    public int DestroyContext(nint context)
    {
        Calls.Add("DestroyContext");
        return 0;
    }

    /// <inheritdoc />
    public int ResetContext(nint context)
    {
        Calls.Add("ResetContext");
        return 0;
    }

    /// <inheritdoc />
    public int SetEnabledUnicodeRanges(nint context, ReadOnlySpan<GestureCharacterRange> ranges)
    {
        Calls.Add("SetEnabledUnicodeRanges");
        Ranges.Clear();
        foreach (var range in ranges)
        {
            Ranges.Add(range);
        }

        return SetRangesResult;
    }

    /// <inheritdoc />
    public int AddStroke(nint context, ReadOnlySpan<GesturePacketProperty> properties, ReadOnlySpan<int> packets, in GestureTransform transform)
    {
        Calls.Add("AddStroke");
        StrokeProperties.Add(properties.ToArray());
        StrokePackets.Add(packets.ToArray());
        Transforms.Add(transform);
        return AddStrokeResult;
    }

    /// <inheritdoc />
    public int EndInkInput(nint context)
    {
        Calls.Add("EndInkInput");
        return 0;
    }

    /// <inheritdoc />
    public int Process(nint context, out bool partialProcessing)
    {
        Calls.Add("Process");
        partialProcessing = false;
        return ProcessResult;
    }

    /// <inheritdoc />
    public int GetAlternateList(nint context, ref GestureRecoRange range, ref uint count, Span<nint> alternates, int breaks)
    {
        Calls.Add("GetAlternateList");
        count = (uint)Math.Min(Alternates.Count, alternates.Length);
        for (var index = 0; index < count; index++)
        {
            alternates[index] = FirstAlternateHandle + index;
        }

        return 0;
    }

    /// <inheritdoc />
    public int DestroyAlternate(nint alternate)
    {
        DestroyedAlternates.Add(alternate);
        return 0;
    }

    /// <inheritdoc />
    public int GetString(nint alternate, out GestureRecoRange range, ref uint size, Span<char> text)
    {
        range = default;
        text[0] = Alternates[(int)(alternate - FirstAlternateHandle)].Gesture;
        size = 1;
        return 0;
    }

    /// <inheritdoc />
    public int GetConfidenceLevel(nint alternate, out GestureRecoRange range, out int confidence)
    {
        range = default;
        confidence = Alternates[(int)(alternate - FirstAlternateHandle)].Level;
        return 0;
    }

    /// <inheritdoc />
    public int GetLatticePtr(nint context, out nint lattice)
    {
        Calls.Add("GetLatticePtr");
        lattice = Lattice;
        return 0;
    }
}
