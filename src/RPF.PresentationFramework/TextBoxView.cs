// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Shows the text, the selection and the caret of a templated <see cref="TextBox"/> inside the content host of its template.</summary>
internal sealed class TextBoxView : FrameworkElement
{
    /// <summary>The text box the view shows the text of.</summary>
    private readonly TextBox _owner;

    /// <summary>Initializes a new instance of the <see cref="TextBoxView"/> class.</summary>
    /// <param name="owner">The text box the view shows the text of.</param>
    internal TextBoxView(TextBox owner) => _owner = owner;

    /// <summary>Measures the text of the owner.</summary>
    /// <param name="availableSize">The available size.</param>
    /// <returns>The size of the text.</returns>
    protected override Size MeasureOverride(Size availableSize) => _owner.MeasureView(availableSize);

    /// <summary>Draws the text of the owner.</summary>
    /// <param name="drawingContext">The drawing context.</param>
    protected override void OnRender(DrawingContext drawingContext) => _owner.DrawView(drawingContext, RenderSize);
}
