// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;
using System.Windows.Shell;

namespace RPF.Presentation;

/// <summary>Applies the state of the taskbar item of one window to the operating system. This interface is an RPF addition to WPF.</summary>
public interface ITaskbarItemSession : IDisposable
{
    /// <summary>Occurs when the operating system lost the state that was applied, such as when the taskbar button is created again, so that the window applies all of it again.</summary>
    event EventHandler? ReapplyRequested;

    /// <summary>Occurs when the user clicks a button on the taskbar thumbnail. The argument is the index of the button in the list last passed to <see cref="SetThumbButtons"/>.</summary>
    event EventHandler<int>? ThumbButtonClicked;

    /// <summary>Applies the progress shown on the taskbar button.</summary>
    /// <param name="state">The kind of progress, or None to hide it.</param>
    /// <param name="value">The completed fraction from 0 to 1. It is not meaningful for None and Indeterminate.</param>
    void SetProgress(TaskbarItemProgressState state, double value);

    /// <summary>Applies the image drawn over the taskbar button.</summary>
    /// <param name="overlay">The image, or null to remove the overlay.</param>
    void SetOverlay(ImageSource? overlay);

    /// <summary>Applies the text shown with the thumbnail of the window.</summary>
    /// <param name="description">The text. It is empty when there is none.</param>
    void SetDescription(string description);

    /// <summary>Applies the part of the window that the thumbnail shows.</summary>
    /// <param name="clip">The part of the client area in device-independent units, or null to show the whole window.</param>
    void SetThumbnailClip(Rect? clip);

    /// <summary>Applies the buttons shown on the thumbnail.</summary>
    /// <param name="buttons">The buttons in order. A platform shows at most seven.</param>
    void SetThumbButtons(IReadOnlyList<ThumbButtonInfo> buttons);
}
