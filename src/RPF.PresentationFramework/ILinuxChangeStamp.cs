// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Tells whether the settings of a Linux desktop may have changed since they were last read, without reading them.</summary>
internal interface ILinuxChangeStamp
{
    /// <summary>Gets a value that differs whenever the places the desktop keeps its settings in were written to.</summary>
    long ChangeStamp { get; }
}
