// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Normalizes the forward end of a pending nested Run without extracting its surviving text.</summary>
public partial class TextPointer
{
    /// <summary>Resolves the ordinary insertion scope or creates a trailing scope beyond a pending Run shell.</summary>
    /// <param name="keepEmptyFormatting">Whether ordinary splitting retains empty formatting halves.</param>
    /// <returns>The inline collection and insertion index.</returns>
    private EditingBoundary GetEditingBoundary(bool keepEmptyFormatting = true) =>
        GetNestedRunEndBoundary() ?? GetOrdinaryEditingBoundary(keepEmptyFormatting);

    /// <summary>Creates an empty copied sibling when a forward nested end leaves the complete original Run.</summary>
    /// <returns>The boundary before the new empty sibling, or null for an ordinary position.</returns>
    private EditingBoundary? GetNestedRunEndBoundary()
    {
        if (Parent is not Run { Parent: Run } nested || LogicalDirection != LogicalDirection.Forward ||
            SymbolOffset != nested.ContentEnd.SymbolOffset)
        {
            return null;
        }

        var original = (Run)nested.Parent;
        while (original.Parent is Run ancestor)
        {
            original = ancestor;
        }

        var owner = original.Parent as TextElement ?? throw new InvalidOperationException("The run has no owner.");
        var collection = GetEditingInlines(owner);
        var after = (Run)RPF.TextElementSplitTypeRegistry.Create(original.GetType())!;
        original.CopyLocalEditingValuesTo(after);
        after.InsertEmptyEditingSibling(collection, collection.IndexOf(original) + 1);
        var index = collection.IndexOf(after);
        if (index < 0 || !ReferenceEquals(after.Parent, owner))
        {
            throw new ArgumentException("The insertion position is not in the original inline scope.");
        }

        return new(owner, collection, index);
    }
}
