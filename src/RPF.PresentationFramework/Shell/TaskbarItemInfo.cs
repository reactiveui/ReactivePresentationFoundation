// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Shell/TaskbarItemInfo.cs.
using System.Windows.Media;

namespace System.Windows.Shell;

#nullable disable annotations

/// <summary>Describes how a window is shown on the taskbar, including its progress, overlay and thumbnail buttons.</summary>
public sealed class TaskbarItemInfo : Freezable
{
    /// <summary>Identifies the Description dependency property.</summary>
    public static readonly DependencyProperty DescriptionProperty = DependencyProperty.Register(
        nameof(Description),
        typeof(string),
        typeof(TaskbarItemInfo),
        new(string.Empty, static (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e)));

    /// <summary>Identifies the Overlay dependency property.</summary>
    public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
        nameof(Overlay),
        typeof(ImageSource),
        typeof(TaskbarItemInfo),
        new(null, static (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e)));

    /// <summary>Identifies the ProgressState dependency property.</summary>
    public static readonly DependencyProperty ProgressStateProperty = DependencyProperty.Register(
        nameof(ProgressState),
        typeof(TaskbarItemProgressState),
        typeof(TaskbarItemInfo),
        new(
            TaskbarItemProgressState.None,
            static (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e),
            static (_, baseValue) => CoerceProgressState((TaskbarItemProgressState)baseValue)));

    /// <summary>Identifies the ProgressValue dependency property.</summary>
    public static readonly DependencyProperty ProgressValueProperty = DependencyProperty.Register(
        nameof(ProgressValue),
        typeof(double),
        typeof(TaskbarItemInfo),
        new(
            0D,
            static (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e),
            static (_, baseValue) => CoerceProgressValue((double)baseValue)));

    /// <summary>Identifies the ThumbButtonInfos dependency property.</summary>
    public static readonly DependencyProperty ThumbButtonInfosProperty = DependencyProperty.Register(
        nameof(ThumbButtonInfos),
        typeof(ThumbButtonInfoCollection),
        typeof(TaskbarItemInfo),
        new(null, static (d, e) => ((TaskbarItemInfo)d).OnThumbButtonInfosChanged(e)));

    /// <summary>Identifies the ThumbnailClipMargin dependency property.</summary>
    public static readonly DependencyProperty ThumbnailClipMarginProperty = DependencyProperty.Register(
        nameof(ThumbnailClipMargin),
        typeof(Thickness),
        typeof(TaskbarItemInfo),
        new(
            default(Thickness),
            static (d, e) => ((TaskbarItemInfo)d).NotifyDependencyPropertyChanged(e),
            static (_, baseValue) => CoerceThumbnailClipMargin((Thickness)baseValue)));

    /// <summary>Initializes a new instance of the <see cref="TaskbarItemInfo"/> class with an empty set of thumbnail buttons.</summary>
    public TaskbarItemInfo()
    {
        SetValue(ThumbButtonInfosProperty, new ThumbButtonInfoCollection());
    }

    /// <summary>Occurs when a property of this item, or something a property holds, changes. The window that shows the item listens to it.</summary>
    internal event EventHandler<DependencyPropertyChangedEventArgs> PropertyChanged;

    /// <summary>Gets or sets the description of the taskbar item.</summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the image overlaid on the taskbar icon.</summary>
    public ImageSource Overlay
    {
        get => (ImageSource)GetValue(OverlayProperty);
        set => SetValue(OverlayProperty, value);
    }

    /// <summary>Gets or sets the progress state shown on the taskbar icon.</summary>
    public TaskbarItemProgressState ProgressState
    {
        get => (TaskbarItemProgressState)GetValue(ProgressStateProperty);
        set => SetValue(ProgressStateProperty, value);
    }

    /// <summary>Gets or sets the progress value, from 0 to 1, shown on the taskbar icon.</summary>
    public double ProgressValue
    {
        get => (double)GetValue(ProgressValueProperty);
        set => SetValue(ProgressValueProperty, value);
    }

    /// <summary>Gets or sets the buttons shown on the taskbar thumbnail.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2305", Justification = "Preserves the WPF public setter of the thumbnail button collection.")]
    public ThumbButtonInfoCollection ThumbButtonInfos
    {
        get => (ThumbButtonInfoCollection)GetValue(ThumbButtonInfosProperty);
        set => SetValue(ThumbButtonInfosProperty, value);
    }

    /// <summary>Gets or sets the margin that clips the window thumbnail.</summary>
    public Thickness ThumbnailClipMargin
    {
        get => (Thickness)GetValue(ThumbnailClipMarginProperty);
        set => SetValue(ThumbnailClipMarginProperty, value);
    }

    /// <summary>Creates a new taskbar item description for the freezable infrastructure.</summary>
    /// <returns>A new taskbar item description.</returns>
    protected override Freezable CreateInstanceCore() => new TaskbarItemInfo();

    /// <summary>Turns a progress state that is not defined into no progress.</summary>
    /// <param name="value">The requested state.</param>
    /// <returns>The state that applies.</returns>
    private static object CoerceProgressState(TaskbarItemProgressState value) =>
        value is TaskbarItemProgressState.Error or TaskbarItemProgressState.Indeterminate or TaskbarItemProgressState.None
            or TaskbarItemProgressState.Normal or TaskbarItemProgressState.Paused
            ? value
            : TaskbarItemProgressState.None;

    /// <summary>Limits a progress value to the range from 0 to 1 and turns NaN into 0.</summary>
    /// <param name="progressValue">The requested value.</param>
    /// <returns>The value that applies.</returns>
    private static double CoerceProgressValue(double progressValue) =>
        double.IsNaN(progressValue) ? 0D : Math.Min(1D, Math.Max(progressValue, 0D));

    /// <summary>Treats a margin with a negative, NaN or infinite side as no margin.</summary>
    /// <param name="margin">The requested margin.</param>
    /// <returns>The margin that applies.</returns>
    private static Thickness CoerceThumbnailClipMargin(Thickness margin) =>
        IsValidSide(margin.Left) && IsValidSide(margin.Top) && IsValidSide(margin.Right) && IsValidSide(margin.Bottom) ? margin : default(Thickness);

    /// <summary>Checks that a side of a margin is a finite value that is not negative.</summary>
    /// <param name="side">The side.</param>
    /// <returns>Whether the side is valid.</returns>
    private static bool IsValidSide(double side) => double.IsFinite(side) && side >= 0D;

    /// <summary>Follows the collection of thumbnail buttons, whose changes and the changes of its buttons reach the window as a change of the property.</summary>
    /// <param name="e">The change.</param>
    private void OnThumbButtonInfosChanged(DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is ThumbButtonInfoCollection oldButtons && !ReferenceEquals(oldButtons, e.NewValue))
        {
            oldButtons.Changed -= OnThumbButtonsChanged;
        }

        if (e.NewValue is ThumbButtonInfoCollection newButtons && !ReferenceEquals(newButtons, e.OldValue))
        {
            newButtons.Changed += OnThumbButtonsChanged;
        }

        NotifyDependencyPropertyChanged(e);
    }

    /// <summary>Reports a change of a thumbnail button, or of the collection of them, as a change of the property.</summary>
    /// <param name="sender">The collection.</param>
    /// <param name="e">The event data.</param>
    private void OnThumbButtonsChanged(object sender, EventArgs e) => NotifyDependencyPropertyChanged(new(ThumbButtonInfosProperty, sender, sender));

    /// <summary>Tells the window that a property changed.</summary>
    /// <param name="e">The change.</param>
    private void NotifyDependencyPropertyChanged(DependencyPropertyChangedEventArgs e) => PropertyChanged?.Invoke(this, e);
}

#nullable restore annotations
