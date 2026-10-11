// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Controls media transport policy for element presentation lifetime.</summary>
public enum MediaState
{
    /// <summary>Allow independent interactive control.</summary>
    Manual = 0,

    /// <summary>Play while this policy applies.</summary>
    Play = 1,

    /// <summary>Release the current session.</summary>
    Close = 2,

    /// <summary>Preroll and pause.</summary>
    Pause = 3,

    /// <summary>Reset to the beginning and stop.</summary>
    Stop = 4,
}
