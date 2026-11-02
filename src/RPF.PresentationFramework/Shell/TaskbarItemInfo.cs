// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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
        new(null));

    /// <summary>Identifies the Overlay dependency property.</summary>
    public static readonly DependencyProperty OverlayProperty = DependencyProperty.Register(
        nameof(Overlay),
        typeof(ImageSource),
        typeof(TaskbarItemInfo),
        new(null));

    /// <summary>Identifies the ProgressState dependency property.</summary>
    public static readonly DependencyProperty ProgressStateProperty = DependencyProperty.Register(
        nameof(ProgressState),
        typeof(TaskbarItemProgressState),
        typeof(TaskbarItemInfo),
        new(TaskbarItemProgressState.None));

    /// <summary>Identifies the ProgressValue dependency property.</summary>
    public static readonly DependencyProperty ProgressValueProperty = DependencyProperty.Register(
        nameof(ProgressValue),
        typeof(double),
        typeof(TaskbarItemInfo),
        new(0D));

    /// <summary>Identifies the ThumbButtonInfos dependency property.</summary>
    public static readonly DependencyProperty ThumbButtonInfosProperty = DependencyProperty.Register(
        nameof(ThumbButtonInfos),
        typeof(ThumbButtonInfoCollection),
        typeof(TaskbarItemInfo),
        new(null));

    /// <summary>Identifies the ThumbnailClipMargin dependency property.</summary>
    public static readonly DependencyProperty ThumbnailClipMarginProperty = DependencyProperty.Register(
        nameof(ThumbnailClipMargin),
        typeof(Thickness),
        typeof(TaskbarItemInfo),
        new(default(Thickness)));

    /// <summary>Initializes a new instance of the <see cref="TaskbarItemInfo"/> class with an empty set of thumbnail buttons.</summary>
    public TaskbarItemInfo()
    {
        SetValue(ThumbButtonInfosProperty, new ThumbButtonInfoCollection());
    }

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
}

#nullable restore annotations
