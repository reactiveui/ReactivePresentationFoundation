// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>A document manager of the Text Services Framework with the context of one text store.</summary>
internal interface ITsfDocument : IDisposable
{
    /// <summary>Gives the document the focus of the window, or takes the focus away so that the text services leave the window alone.</summary>
    /// <param name="enabled">Whether the text services may use the document.</param>
    void SetFocus(bool enabled);

    /// <summary>Reads the display attributes that the text services gave to the clauses of the composition.</summary>
    /// <param name="start">The start of the composition in the document.</param>
    /// <param name="end">The end of the composition.</param>
    /// <returns>The clauses relative to the start of the composition, or null when the text services gave none.</returns>
    IReadOnlyList<ImePreeditRun>? ReadRuns(int start, int end);

    /// <summary>Asks the text services whether a range can be reconverted, and reconverts it.</summary>
    /// <param name="start">The start of the range.</param>
    /// <param name="end">The end of the range.</param>
    /// <param name="reconvert">Whether to start the reconversion, or only to ask.</param>
    /// <returns>True when the text services can reconvert the range.</returns>
    bool QueryReconversion(int start, int end, bool reconvert);

    /// <summary>Ends the composition of the text services without a result.</summary>
    void TerminateComposition();
}
