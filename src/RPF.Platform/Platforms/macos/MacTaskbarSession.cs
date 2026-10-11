// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Shell;

namespace RPF.Platform.MacOS;

/// <summary>
/// Applies the taskbar item of a window to the dock tile of the application: the progress becomes a bar drawn on the tile, the overlay is drawn over the icon,
/// and a short description becomes the badge. The dock has no thumbnail, so the thumbnail clip and the thumbnail buttons are not applied, and no click or loss of state is ever reported.
/// </summary>
/// <param name="tile">The dock tile that all windows share.</param>
internal sealed class MacTaskbarSession(MacDockTileController tile) : ITaskbarItemSession
{
    /// <summary>Whether this session drew a progress bar.</summary>
    private bool _progressApplied;

    /// <summary>Whether this session drew an overlay.</summary>
    private bool _overlayApplied;

    /// <summary>Whether this session set a badge.</summary>
    private bool _badgeApplied;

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
        var progress = MacDockProgress.From(state, value);
        _progressApplied = progress.Visible;
        tile.SetProgress(progress);
    }

    /// <inheritdoc/>
    public void SetOverlay(ImageSource? overlay)
    {
        var image = overlay is null ? null : MacBgraImage.From(overlay);
        _overlayApplied = image is not null;
        tile.SetOverlay(image);
    }

    /// <inheritdoc/>
    public void SetDescription(string description)
    {
        var badge = MacBadgeText.From(description);
        _badgeApplied = badge is not null;
        MacDockTileController.SetBadge(badge);
    }

    /// <inheritdoc/>
    public void SetThumbnailClip(Rect? clip)
    {
        // The dock shows no thumbnail of the window.
    }

    /// <inheritdoc/>
    public void SetThumbButtons(IReadOnlyList<ThumbButtonInfo> buttons)
    {
        // The dock tile has no buttons.
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (_progressApplied)
        {
            _progressApplied = false;
            tile.SetProgress(MacDockProgress.Hidden);
        }

        if (_overlayApplied)
        {
            _overlayApplied = false;
            tile.SetOverlay(null);
        }

        if (!_badgeApplied)
        {
            return;
        }

        _badgeApplied = false;
        MacDockTileController.SetBadge(null);
    }
}
