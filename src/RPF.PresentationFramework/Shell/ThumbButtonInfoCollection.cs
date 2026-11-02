// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Shell;

/// <summary>Holds the thumbnail buttons of a taskbar item.</summary>
public class ThumbButtonInfoCollection : FreezableCollection<ThumbButtonInfo>
{
    /// <summary>Creates a new collection for the freezable infrastructure.</summary>
    /// <returns>A new, empty collection.</returns>
    protected override Freezable CreateInstanceCore() => new ThumbButtonInfoCollection();
}
