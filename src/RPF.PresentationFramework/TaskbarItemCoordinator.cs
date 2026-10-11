// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Window.cs (ApplyTaskbarItemInfo, OnTaskbarItemInfoSubPropertyChanged, UpdateTaskbar*).
using System.Windows.Shell;

namespace RPF.Presentation;

/// <summary>Carries the <see cref="TaskbarItemInfo"/> of one window to the <see cref="ITaskbarItemBackend"/>: all of it when the window is shown, then each part when it changes.</summary>
internal sealed class TaskbarItemCoordinator : IDisposable
{
    /// <summary>The window.</summary>
    private readonly Window _window;

    /// <summary>The item that the window currently has.</summary>
    private TaskbarItemInfo? _info;

    /// <summary>The session of the backend, or null while the window has none.</summary>
    private ITaskbarItemSession? _session;

    /// <summary>Initializes a new instance of the <see cref="TaskbarItemCoordinator"/> class.</summary>
    /// <param name="window">The window whose taskbar item is carried.</param>
    internal TaskbarItemCoordinator(Window window) => _window = window;

    /// <summary>Ends the connection to the backend.</summary>
    public void Dispose()
    {
        if (_info is not null)
        {
            _info.PropertyChanged -= OnItemPropertyChanged;
        }

        var session = _session;
        _session = null;
        if (session is null)
        {
            return;
        }

        session.ReapplyRequested -= OnReapplyRequested;
        session.ThumbButtonClicked -= OnThumbButtonClicked;
        session.Dispose();
    }

    /// <summary>Computes the part of the client area that the thumbnail shows.</summary>
    /// <param name="margin">The margin that is cut off on each side.</param>
    /// <param name="width">The width of the client area.</param>
    /// <param name="height">The height of the client area.</param>
    /// <returns>The part that remains, or an empty rectangle when the margins cover the client area.</returns>
    internal static Rect ClipOf(Thickness margin, double width, double height)
    {
        // A client area that the margins cover shows nothing, which is different from showing everything.
        return margin.Left + margin.Right >= width || margin.Top + margin.Bottom >= height
            ? new(0, 0, 0, 0)
            : new(margin.Left, margin.Top, width - margin.Left - margin.Right, height - margin.Top - margin.Bottom);
    }

    /// <summary>Follows another taskbar item and applies it when the window is shown.</summary>
    /// <param name="oldInfo">The item the window had.</param>
    /// <param name="newInfo">The item the window has now.</param>
    internal void Replace(TaskbarItemInfo? oldInfo, TaskbarItemInfo? newInfo)
    {
        if (oldInfo is not null)
        {
            oldInfo.PropertyChanged -= OnItemPropertyChanged;
        }

        _info = newInfo;
        if (newInfo is not null)
        {
            newInfo.PropertyChanged += OnItemPropertyChanged;
        }

        Apply();
    }

    /// <summary>Applies the whole taskbar item. A window that is not shown yet does it when it is shown.</summary>
    internal void Apply()
    {
        if (!_window.HasShownHost)
        {
            return;
        }

        // Without an item there is nothing to apply and nothing to remove.
        if (_session is null && (_info is null || !TryOpen()))
        {
            return;
        }

        ApplyProgress();
        ApplyOverlay();
        ApplyDescription();
        ApplyThumbnailClip();
        ApplyThumbButtons();
    }

    /// <summary>Asks the backend for a session.</summary>
    /// <returns>Whether the platform has a taskbar item for the window.</returns>
    private bool TryOpen()
    {
        var session = PresentationRuntime.TaskbarItemBackend?.Open(_window);
        if (session is null)
        {
            return false;
        }

        _session = session;
        session.ReapplyRequested += OnReapplyRequested;
        session.ThumbButtonClicked += OnThumbButtonClicked;
        return true;
    }

    /// <summary>Applies the progress state and value.</summary>
    private void ApplyProgress() => _session?.SetProgress(_info?.ProgressState ?? TaskbarItemProgressState.None, _info?.ProgressValue ?? 0D);

    /// <summary>Applies the overlay image.</summary>
    private void ApplyOverlay() => _session?.SetOverlay(_info?.Overlay);

    /// <summary>Applies the description.</summary>
    private void ApplyDescription() => _session?.SetDescription(_info?.Description ?? string.Empty);

    /// <summary>Applies the clip of the thumbnail.</summary>
    private void ApplyThumbnailClip()
    {
        if (_session is null)
        {
            return;
        }

        // A minimized window has no client area to clip, so the clip stays as it was.
        if (_window.WindowState == WindowState.Minimized)
        {
            return;
        }

        var margin = _info?.ThumbnailClipMargin ?? default;
        if (margin.Left == 0 && margin.Top == 0 && margin.Right == 0 && margin.Bottom == 0)
        {
            _session.SetThumbnailClip(null);
            return;
        }

        _session.SetThumbnailClip(ClipOf(margin, _window.ActualWidth, _window.ActualHeight));
    }

    /// <summary>Applies the thumbnail buttons.</summary>
    private void ApplyThumbButtons()
    {
        if (_session is null)
        {
            return;
        }

        var buttons = _info?.ThumbButtonInfos;
        _session.SetThumbButtons(buttons is null ? [] : [.. buttons]);
    }

    /// <summary>Applies the part of the item that changed.</summary>
    /// <param name="sender">The item.</param>
    /// <param name="e">The change.</param>
    private void OnItemPropertyChanged(object? sender, DependencyPropertyChangedEventArgs e)
    {
        // Changes before the backend has a session are applied with everything else when the window is shown.
        if (_session is null || !ReferenceEquals(sender, _info))
        {
            return;
        }

        var property = e.Property;
        if (property == TaskbarItemInfo.ProgressStateProperty || property == TaskbarItemInfo.ProgressValueProperty)
        {
            ApplyProgress();
        }
        else if (property == TaskbarItemInfo.OverlayProperty)
        {
            ApplyOverlay();
        }
        else if (property == TaskbarItemInfo.DescriptionProperty)
        {
            ApplyDescription();
        }
        else if (property == TaskbarItemInfo.ThumbnailClipMarginProperty)
        {
            ApplyThumbnailClip();
        }
        else if (property == TaskbarItemInfo.ThumbButtonInfosProperty)
        {
            ApplyThumbButtons();
        }
    }

    /// <summary>Applies everything again when the platform lost it.</summary>
    /// <param name="sender">The session.</param>
    /// <param name="e">The event data.</param>
    private void OnReapplyRequested(object? sender, EventArgs e)
    {
        if (!_window.CheckAccess())
        {
            _ = _window.Dispatcher.BeginInvoke(Apply);
            return;
        }

        Apply();
    }

    /// <summary>Runs the click of a thumbnail button on the thread of the window.</summary>
    /// <param name="sender">The session.</param>
    /// <param name="index">The index of the button.</param>
    private void OnThumbButtonClicked(object? sender, int index)
    {
        if (!_window.CheckAccess())
        {
            _ = _window.Dispatcher.BeginInvoke(() => InvokeButton(index));
            return;
        }

        InvokeButton(index);
    }

    /// <summary>Raises the click of a button of the item.</summary>
    /// <param name="index">The index of the button.</param>
    private void InvokeButton(int index)
    {
        var buttons = _info?.ThumbButtonInfos;
        if (buttons is null || index < 0 || index >= buttons.Count)
        {
            return;
        }

        buttons[index].InvokeClick();
    }
}
