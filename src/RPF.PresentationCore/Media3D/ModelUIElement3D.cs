// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using System.Windows.Markup;

namespace System.Windows.Media.Media3D;

/// <summary>Hosts a single three-dimensional model that participates in input.</summary>
[ContentProperty("Model")]
public sealed class ModelUIElement3D : UIElement3D
{
    /// <summary>Identifies the <see cref="Model"/> dependency property.</summary>
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
        nameof(Model),
        typeof(Model3D),
        typeof(ModelUIElement3D),
        new(null, static (owner, args) => ((ModelUIElement3D)owner).Visual3DModel = (Model3D?)args.NewValue));

    /// <summary>Gets or sets the displayed model.</summary>
    public new Model3D? Model
    {
        get => (Model3D?)GetValue(ModelProperty);
        set => SetValue(ModelProperty, value);
    }

    /// <inheritdoc/>
    protected override AutomationPeer OnCreateAutomationPeer() => new UIElement3DAutomationPeer(this);
}
