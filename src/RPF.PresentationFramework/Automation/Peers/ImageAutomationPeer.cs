// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes an <see cref="Image"/> to automation clients.</summary>
public class ImageAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="ImageAutomationPeer"/> class.</summary>
    /// <param name="owner">The image.</param>
    public ImageAutomationPeer(Image owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Image;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Image);
}
