// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace System.Windows.Automation.Peers;

#nullable disable annotations

/// <summary>Represents the ribbon gallery category data automation peer.</summary>
public class RibbonGalleryCategoryDataAutomationPeer : ItemAutomationPeer, IScrollItemProvider
{
    /// <summary>Initializes a new instance of the <see cref="RibbonGalleryCategoryDataAutomationPeer"/> class.</summary>
    /// <param name="owner">The owner.</param>
    /// <param name="itemsControlAutomationPeer">The items control automation peer.</param>
    public RibbonGalleryCategoryDataAutomationPeer(object owner, ItemsControlAutomationPeer itemsControlAutomationPeer)
        : base(owner, itemsControlAutomationPeer)
    {
    }

    /// <summary>Gets the automation control type core.</summary>
    /// <returns>The automation control type.</returns>
    protected override AutomationControlType GetAutomationControlTypeCore() =>
        throw new NotSupportedException("RibbonGalleryCategoryDataAutomationPeer.GetAutomationControlTypeCore is not implemented by RPF yet.");

    /// <summary>Gets the class name core.</summary>
    /// <returns>The string.</returns>
    protected override string GetClassNameCore() => "RibbonGalleryCategory";

    /// <inheritdoc/>
    void IScrollItemProvider.ScrollIntoView() => throw new NotSupportedException("RibbonGalleryCategoryDataAutomationPeer.ScrollIntoView is not implemented by RPF yet.");
}
