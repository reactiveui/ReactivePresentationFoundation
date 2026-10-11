// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Provides panel behavior.</summary>
public class Panel : FrameworkElement
{
    /// <summary>Identifies the background dependency property.</summary>
    public static readonly DependencyProperty BackgroundProperty = DependencyProperty.Register(nameof(Background), typeof(Brush), typeof(Panel));

    /// <summary>Initializes a new instance of the <see cref="Panel"/> class.</summary>
    public Panel()
    {
        Children = new(AddChildVisual, RemoveChildVisual);
    }

    /// <summary>Gets the children.</summary>
    public UIElementCollection Children { get; }

    /// <summary>Gets or sets the background.</summary>
    public Brush? Background { get => (Brush?)GetValue(BackgroundProperty); set => SetValue(BackgroundProperty, value); }

    /// <summary>Invalidates the visual when a dependency property changes.</summary>
    /// <param name="args">The property change.</param>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs args)
    {
        base.OnPropertyChanged(args);
        InvalidateVisual();
    }

    /// <summary>Performs the on render operation.</summary>
    /// <param name = "drawingContext">The drawingContext value.</param>
    protected override void OnRender(DrawingContext drawingContext)
    {
        drawingContext.DrawRectangle(Background, null, new(0, 0, ActualWidth, ActualHeight));
    }
}
