// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation.Peers;

/// <summary>Exposes a <see cref="Viewport3D"/> to automation clients.</summary>
public class Viewport3DAutomationPeer : FrameworkElementAutomationPeer
{
    /// <summary>Initializes a new instance of the <see cref="Viewport3DAutomationPeer"/> class.</summary>
    /// <param name="owner">The viewport.</param>
    public Viewport3DAutomationPeer(Viewport3D owner)
        : base(owner)
    {
    }

    /// <inheritdoc/>
    protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Custom;

    /// <inheritdoc/>
    protected override string GetClassNameCore() => nameof(Viewport3D);
}
