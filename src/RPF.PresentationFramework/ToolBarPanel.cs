// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges the items of a tool bar in a stack along the tool bar orientation.</summary>
public class ToolBarPanel : StackPanel
{
    /// <summary>Initializes a new instance of the <see cref="ToolBarPanel"/> class that stacks vertically.</summary>
    public ToolBarPanel() => Orientation = Orientation.Vertical;
}
