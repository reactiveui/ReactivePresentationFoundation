// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Reads the high contrast setting of the desktop. RPF has one for Windows, GNOME and macOS; a host or a test can supply another.</summary>
public interface IHighContrastSource
{
    /// <summary>Gets a value indicating whether the user asked the desktop for high contrast. The setting is read each time.</summary>
    bool IsHighContrast { get; }
}
