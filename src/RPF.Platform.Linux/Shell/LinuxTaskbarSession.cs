// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;
using System.Windows.Shell;
using RPF.Presentation;

namespace RPF.Platform.Linux;

/// <summary>
/// Applies the progress state and value of a taskbar item to the launcher entry. The launcher entry has no overlay, description, thumbnail or
/// thumbnail buttons, so those calls do nothing, and it never reports a click or loses the state.
/// </summary>
/// <param name="publisher">Sends the properties to the launcher.</param>
internal sealed class LinuxTaskbarSession(LauncherEntryPublisher publisher) : ITaskbarItemSession
{
    /// <summary>Whether this session set the progress, which it takes back when it ends.</summary>
    private bool _applied;

    /// <inheritdoc/>
    public event EventHandler? ReapplyRequested
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public event EventHandler<int>? ThumbButtonClicked
    {
        add { }
        remove { }
    }

    /// <inheritdoc/>
    public void SetProgress(TaskbarItemProgressState state, double value)
    {
        _applied = state != TaskbarItemProgressState.None;
        publisher.SetProgress(state, value);
    }

    /// <inheritdoc/>
    public void SetOverlay(ImageSource? overlay)
    {
    }

    /// <inheritdoc/>
    public void SetDescription(string description)
    {
    }

    /// <inheritdoc/>
    public void SetThumbnailClip(Rect? clip)
    {
    }

    /// <inheritdoc/>
    public void SetThumbButtons(IReadOnlyList<ThumbButtonInfo> buttons)
    {
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!_applied)
        {
            return;
        }

        _applied = false;
        publisher.SetProgress(TaskbarItemProgressState.None, 0);
    }
}
