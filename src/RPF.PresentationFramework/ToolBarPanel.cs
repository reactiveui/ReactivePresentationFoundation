// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls.Primitives;

/// <summary>Arranges the items of a tool bar in a stack along the tool bar orientation.</summary>
public class ToolBarPanel : StackPanel
{
    /// <summary>Initializes a new instance of the <see cref="ToolBarPanel"/> class that stacks vertically.</summary>
    public ToolBarPanel() => Orientation = Orientation.Vertical;

    /// <summary>Measures the stacked items using the stack panel layout.</summary>
    /// <param name="constraint">The available size.</param>
    /// <returns>The desired size.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Panel override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Panel override parameter name.")]
    protected override Size MeasureOverride(Size constraint) => MeasureCore(constraint);

    /// <summary>Arranges the stacked items using the stack panel layout.</summary>
    /// <param name="arrangeBounds">The allocated size.</param>
    /// <returns>The arranged size.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1725", Justification = "Retains the pinned WPF Panel override parameter name.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1318", Justification = "Retains the pinned WPF Panel override parameter name.")]
    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        ArrangeCore(arrangeBounds);
        return arrangeBounds;
    }
}
