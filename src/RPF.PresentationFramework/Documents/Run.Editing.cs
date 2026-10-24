// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains a physical nested text shell while its split initialization is published.</summary>
public partial class Run
{
    /// <summary>Identifies the initial shell text assignment already journaled as a split.</summary>
    private bool _initializingEditingText;

    /// <summary>Gets the physical child retained until the split is lifted into a sibling.</summary>
    internal Run? EditingSplitChild { get; private set; }

    /// <summary>Gets the prefix length preceding the physical child.</summary>
    internal int EditingSplitOffset { get; private set; }

    /// <summary>Gets the text physically owned by this shell, excluding a nested trailing shell.</summary>
    internal string PhysicalText => EditingSplitChild is null ? Text : Text[..Math.Min(EditingSplitOffset, Text.Length)];

    /// <summary>Attaches the trailing shell inside its original Run before publishing text initialization.</summary>
    /// <param name="child">The new trailing shell.</param>
    /// <param name="offset">The retained prefix length.</param>
    internal void BeginEditingSplit(Run child, int offset)
    {
        EditingSplitChild = child;
        EditingSplitOffset = offset;
        child.SetParentWithoutNotification(this);
    }

    /// <summary>Removes the physical child immediately before it becomes a sibling.</summary>
    internal void EndEditingSplit() => EditingSplitChild = null;

    /// <summary>Publishes initial shell text without applying a second text-edit journal.</summary>
    /// <param name="text">The physically transferred text.</param>
    internal void InitializeEditingText(string text)
    {
        _initializingEditingText = true;
        try
        {
            Text = text;
        }
        finally
        {
            _initializingEditingText = false;
        }
    }
}
