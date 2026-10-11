// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/Win32/UnsafeNativeMethodsTablet.cs.
namespace MS.Internal.Ink.GestureRecognition;

/// <summary>
/// The functions of the Tablet PC gesture recognizer (<c>mshwgst.dll</c>) that the gesture recognizer calls. Every function returns an HRESULT, which is negative on failure.
/// Tests use a fake.
/// </summary>
internal interface IMshwgstApi
{
    /// <summary>Gets a value indicating whether the library exports <c>GetAlternateList</c>; otherwise the results are read from the lattice.</summary>
    bool HasGetAlternateList { get; }

    /// <summary>Creates the recognizer of a class.</summary>
    /// <param name="classId">The class of the recognizer.</param>
    /// <param name="recognizer">Receives the handle of the recognizer.</param>
    /// <returns>The HRESULT.</returns>
    int CreateRecognizer(in Guid classId, out nint recognizer);

    /// <summary>Destroys a recognizer.</summary>
    /// <param name="recognizer">The handle.</param>
    /// <returns>The HRESULT.</returns>
    int DestroyRecognizer(nint recognizer);

    /// <summary>Creates a context of a recognizer.</summary>
    /// <param name="recognizer">The handle of the recognizer.</param>
    /// <param name="context">Receives the handle of the context.</param>
    /// <returns>The HRESULT.</returns>
    int CreateContext(nint recognizer, out nint context);

    /// <summary>Destroys a context.</summary>
    /// <param name="context">The handle.</param>
    /// <returns>The HRESULT.</returns>
    int DestroyContext(nint context);

    /// <summary>Removes the strokes and the results from a context.</summary>
    /// <param name="context">The handle.</param>
    /// <returns>The HRESULT.</returns>
    int ResetContext(nint context);

    /// <summary>Sets the ranges of gestures that a context recognizes.</summary>
    /// <param name="context">The handle.</param>
    /// <param name="ranges">The ranges.</param>
    /// <returns>The HRESULT.</returns>
    int SetEnabledUnicodeRanges(nint context, ReadOnlySpan<GestureCharacterRange> ranges);

    /// <summary>Adds a stroke to a context.</summary>
    /// <param name="context">The handle.</param>
    /// <param name="properties">The properties of each packet, in order.</param>
    /// <param name="packets">The values of the packets: the properties of the first packet, then those of the second and so on.</param>
    /// <param name="transform">The transformation of the stroke.</param>
    /// <returns>The HRESULT.</returns>
    int AddStroke(nint context, ReadOnlySpan<GesturePacketProperty> properties, ReadOnlySpan<int> packets, in GestureTransform transform);

    /// <summary>Ends the input of strokes to a context.</summary>
    /// <param name="context">The handle.</param>
    /// <returns>The HRESULT.</returns>
    int EndInkInput(nint context);

    /// <summary>Recognizes the strokes of a context.</summary>
    /// <param name="context">The handle.</param>
    /// <param name="partialProcessing">Receives whether the recognition is not finished.</param>
    /// <returns>The HRESULT.</returns>
    int Process(nint context, out bool partialProcessing);

    /// <summary>Gets the alternatives of a range of the recognized text.</summary>
    /// <param name="context">The handle.</param>
    /// <param name="range">The range, which is updated.</param>
    /// <param name="count">The size of <paramref name="alternates"/> on entry and the number of alternatives on return.</param>
    /// <param name="alternates">Receives the handles of the alternatives.</param>
    /// <param name="breaks">How the alternatives break the range: zero for the same breaks.</param>
    /// <returns>The HRESULT.</returns>
    int GetAlternateList(nint context, ref GestureRecoRange range, ref uint count, Span<nint> alternates, int breaks);

    /// <summary>Destroys an alternative.</summary>
    /// <param name="alternate">The handle.</param>
    /// <returns>The HRESULT.</returns>
    int DestroyAlternate(nint alternate);

    /// <summary>Gets the text of an alternative.</summary>
    /// <param name="alternate">The handle.</param>
    /// <param name="range">Receives the range of the alternative.</param>
    /// <param name="size">The size of <paramref name="text"/> on entry and the length of the text on return.</param>
    /// <param name="text">Receives the characters.</param>
    /// <returns>The HRESULT.</returns>
    int GetString(nint alternate, out GestureRecoRange range, ref uint size, Span<char> text);

    /// <summary>Gets the confidence of an alternative.</summary>
    /// <param name="alternate">The handle.</param>
    /// <param name="range">Receives the range of the alternative.</param>
    /// <param name="confidence">Receives the confidence: zero for strong, one for intermediate and two for poor.</param>
    /// <returns>The HRESULT.</returns>
    int GetConfidenceLevel(nint alternate, out GestureRecoRange range, out int confidence);

    /// <summary>Gets the lattice of the results of a context. The recognizer owns the memory until the context is reset.</summary>
    /// <param name="context">The handle.</param>
    /// <param name="lattice">Receives the address of the lattice.</param>
    /// <returns>The HRESULT.</returns>
    int GetLatticePtr(nint context, out nint lattice);
}
