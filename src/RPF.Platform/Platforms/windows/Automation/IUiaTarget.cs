// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Windows;

/// <summary>A managed object that native UI Automation code reaches through a <see cref="UiaComObject"/>.</summary>
internal interface IUiaTarget
{
    /// <summary>Gets the bridge that owns the object.</summary>
    UiaBridge Bridge { get; }
}
