// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Scrolling hooks for <see cref="Control"/>.</summary>
public partial class Control
{
    /// <summary>Gets a value indicating whether the control handles keyboard scrolling itself.</summary>
    protected internal virtual bool HandlesScrolling => false;
}
