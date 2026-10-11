// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines inherited flow direction for flow blocks.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the inherited content flow direction.</summary>
    public static readonly DependencyProperty FlowDirectionProperty = FrameworkElement.FlowDirectionProperty.AddOwner(typeof(Block));

    /// <summary>Gets or sets the content flow direction.</summary>
    public FlowDirection FlowDirection { get => (FlowDirection)GetValue(FlowDirectionProperty)!; set => SetValue(FlowDirectionProperty, value); }
}
