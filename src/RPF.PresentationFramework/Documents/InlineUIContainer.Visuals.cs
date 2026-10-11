// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains the visual island for a logically owned inline element.</summary>
public partial class InlineUIContainer
{
    /// <summary>Keeps the visual wrapper independent of the current text display owner.</summary>
    private MS.Internal.Documents.UIElementIsland? _island;

    /// <summary>Gets an already materialized wrapper without creating visual membership.</summary>
    internal MS.Internal.Documents.UIElementIsland? ExistingVisualIsland => _island is { Root: not null } ? _island : null;

    /// <summary>Gets the actual enclosing text block through current inline ownership.</summary>
    internal TextBlock? TextBlockOwner
    {
        get
        {
            for (DependencyObject? ancestor = Parent; ancestor is not null; ancestor = (ancestor as FrameworkContentElement)?.Parent)
            {
                if (ancestor is TextBlock block)
                {
                    return block;
                }
            }

            return null;
        }
    }

    /// <summary>Materializes one retained island while allowing attachment callbacks to replace the child.</summary>
    /// <returns>The island containing the currently owned child, or null for empty inline content.</returns>
    internal MS.Internal.Documents.UIElementIsland? GetVisualIsland()
    {
        VerifyAccess();
        if (Child is not { } child)
        {
            return null;
        }

        if (_island is null)
        {
            var island = new MS.Internal.Documents.UIElementIsland(this);
            island.PrepareRootAttachment(child);
            _island = island;
            var changes = island.CommitRootReplacement(child);
            changes.Added?.Invoke();
        }

        return _island is { Root: not null } current && ReferenceEquals(current.Root, Child) ? current : null;
    }
}
