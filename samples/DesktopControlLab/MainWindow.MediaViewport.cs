// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace DesktopControlLab;

/// <summary>Owns the independent media and three-dimensional lab window.</summary>
public partial class MainWindow
{
    /// <summary>The owned lab window, cleared when that window closes.</summary>
    private MediaViewportLabWindow? _mediaLab;

    /// <summary>Creates and shows one owned lab window until it closes.</summary>
    private void OpenMediaLab()
    {
        if (_mediaLab is not null)
        {
            return;
        }

        _mediaLab = new MediaViewportLabWindow(_ => _mediaLab = null) { Owner = this };
        _mediaLab.Show();
    }

    /// <summary>Closes the owned lab window during owner shutdown.</summary>
    private void CloseMediaLab() => _mediaLab?.Close();
}
