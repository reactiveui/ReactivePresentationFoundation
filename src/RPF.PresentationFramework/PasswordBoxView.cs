// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Shows the mask, the selection and the caret of a templated <see cref="PasswordBox"/> inside the content host of its template.</summary>
internal sealed class PasswordBoxView : FrameworkElement
{
    /// <summary>The password box the view shows the mask of.</summary>
    private readonly PasswordBox _owner;

    /// <summary>Initializes a new instance of the <see cref="PasswordBoxView"/> class.</summary>
    /// <param name="owner">The password box the view shows the mask of.</param>
    internal PasswordBoxView(PasswordBox owner) => _owner = owner;

    /// <summary>Measures the line of the owner.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size of the line.</returns>
    protected override Size MeasureOverride(Size availableSize) => _owner.MeasureView();

    /// <summary>Draws the mask of the owner.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext) => _owner.DrawView(drawingContext, RenderSize);
}
