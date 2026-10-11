// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Maps fixture UTF-16 text offsets to canonical document symbol positions.</summary>
internal static class DocumentTextPositions
{
    /// <summary>Finds a position whose extracted text prefix has the requested length.</summary>
    /// <param name="document">The fixture document.</param>
    /// <param name="offset">The UTF-16 offset in its extracted text.</param>
    /// <returns>An insertion position with the exact prefix length, or an exact raw position when insertion normalization would change that length.</returns>
    internal static TextPointer AtTextOffset(FlowDocument document, int offset)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentOutOfRangeException.ThrowIfNegative(offset);
        TextPointer? exact = null;
        for (TextPointer? candidate = document.ContentStart; candidate is not null; candidate = candidate.GetPositionAtOffset(1))
        {
            if (new TextRange(document.ContentStart, candidate).Text.Length != offset)
            {
                continue;
            }

            exact ??= candidate;
            var forward = candidate.GetInsertionPosition(LogicalDirection.Forward);
            if (new TextRange(document.ContentStart, forward).Text.Length == offset)
            {
                return forward;
            }

            var backward = candidate.GetInsertionPosition(LogicalDirection.Backward);
            if (new TextRange(document.ContentStart, backward).Text.Length == offset)
            {
                return backward;
            }
        }

        // Surrogate-interior fixtures deliberately exercise the editor's normalization.
        return exact ?? throw new ArgumentOutOfRangeException(nameof(offset), offset, "No canonical symbol position has the requested text prefix length.");
    }
}
