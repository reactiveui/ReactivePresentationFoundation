// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Transfers existing characters during formatting coalescence.</summary>
public partial class Run
{
    /// <summary>Gets or sets whether a hosted editing operation has removed this shell's tags.</summary>
    internal bool IsHostedEditingShellExtracted { get; set; }

    /// <summary>Moves existing physical characters without publishing a new text assignment.</summary>
    /// <param name="target">The independent physical character owner.</param>
    internal void TransferHostedTextTo(Run target)
    {
        target._physicalText = _physicalText;
        _physicalText = string.Empty;
    }

    /// <summary>Publishes the text enclosed by a newly expanded hosted shell.</summary>
    internal void PublishHostedMergedText()
    {
        var mutation = _physicalMutation;
        var previous = CaptureDeferredCurrentValue(TextProperty);
        var observerPrevious = CapturePhysicalObserverPrevious(TextProperty, previous, GetPhysicalTextContent);
        _physicalMutation = new(0, 0, 0);
        try
        {
            PublishTextRangeChange(previous, GetPhysicalTextContent(), observerPrevious, preserveActivePublication: true);
        }
        finally
        {
            _physicalMutation = mutation;
        }
    }

    /// <summary>Removes an enclosed shell while retaining its characters in this owner.</summary>
    /// <param name="trailing">The enclosed character owner.</param>
    internal void CommitHostedMergedText(Run trailing)
    {
        _physicalText = string.Concat(_physicalText, trailing.PhysicalText);
        trailing._physicalText = string.Empty;
        EndEditingSplit();
    }

    /// <summary>Transfers existing trailing characters without publishing a second text edit.</summary>
    /// <param name="trailing">The adjoining physical text owner.</param>
    internal void MergeResetText(Run trailing)
    {
        _physicalText = string.Concat(_physicalText, trailing.PhysicalText);
        trailing._physicalText = string.Empty;
        InitializeEditingText();
    }
}
