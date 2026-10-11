// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Exposes inline formatting properties.</summary>
public abstract partial class Inline
{
    /// <summary>Identifies the inline-owned text decorations.</summary>
    public static new readonly DependencyProperty TextDecorationsProperty = TextElement.TextDecorationsProperty;

    /// <summary>Identifies the shared inherited flow direction.</summary>
    public static readonly DependencyProperty FlowDirectionProperty = FrameworkElement.FlowDirectionProperty.AddOwner(typeof(Inline));

    /// <summary>Gets or sets decorations applied to inline text.</summary>
#nullable disable annotations
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2305", Justification = "WPF requires a replaceable TextDecorations collection.")]
    public new TextDecorationCollection TextDecorations { get => (TextDecorationCollection)GetValue(TextDecorationsProperty); set => SetValue(TextDecorationsProperty, value); }
#nullable restore annotations

    /// <summary>Gets or sets the inherited inline flow direction.</summary>
    public FlowDirection FlowDirection { get => (FlowDirection)GetValue(FlowDirectionProperty)!; set => SetValue(FlowDirectionProperty, value); }
}
