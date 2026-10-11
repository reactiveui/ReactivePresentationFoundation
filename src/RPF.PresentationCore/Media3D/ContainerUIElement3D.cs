// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Hosts a collection of three-dimensional visuals that participate in input.</summary>
[ContentProperty("Children")]
public sealed class ContainerUIElement3D : UIElement3D
{
    /// <summary>Stores the owned child collection.</summary>
    private Visual3DCollection? _children;

    /// <summary>Gets the owned three-dimensional visual children.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public Visual3DCollection Children
    {
        get
        {
            VerifyAccess();
            return _children ??= new(this);
        }
    }

    /// <inheritdoc/>
    protected override int Visual3DChildrenCount => _children?.Count ?? 0;

    /// <inheritdoc/>
    protected override Visual3D GetVisual3DChild(int index)
    {
        if (_children is null || (uint)index >= (uint)_children.Count)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return _children[index];
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new UIElement3DAutomationPeer(this);
}
