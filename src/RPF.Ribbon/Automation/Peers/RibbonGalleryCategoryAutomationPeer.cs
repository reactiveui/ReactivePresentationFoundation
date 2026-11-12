// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Ribbon;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon gallery category automation peer.</summary>
public class RibbonGalleryCategoryAutomationPeer : ItemsControlAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryCategoryAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    public RibbonGalleryCategoryAutomationPeer(RibbonGalleryCategory owner)
        : base(owner)
    {
    }

    /// <summary>Performs the create item automation peer operation.</summary>
    /// <param name="item">The item.</param>
    /// <returns>The item automation peer.</returns>
    protected override ItemAutomationPeer CreateItemAutomationPeer(object item) =>
        throw new NotSupportedException("RibbonGalleryCategoryAutomationPeer.CreateItemAutomationPeer is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonGalleryCategory";
}
