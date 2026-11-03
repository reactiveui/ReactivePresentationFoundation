// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="TextElement"/> to automation clients.</summary>
public class TextElementAutomationPeer : ContentTextAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="TextElementAutomationPeer"/> class.</summary>
    /// <param name="owner">The text element.</param>
    public TextElementAutomationPeer(TextElement owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override Rect GetBoundingRectangleCore() => Rect.Empty;

    /// <inheritdoc/>
    protected override List<AutomationPeer> GetChildrenCore() => [];

    /// <inheritdoc/>
    protected override Point GetClickablePointCore() => new(double.NaN, double.NaN);

    /// <inheritdoc/>
    protected override bool IsOffscreenCore() => GetBoundingRectangleCore().IsEmpty;
}
