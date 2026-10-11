// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace Microsoft.Win32;

/// <summary>Shares the established GTK owner thread with desktop palette integration.</summary>
internal sealed partial class GtkFileDialog
{
    /// <summary>Initializes GTK on the same owner thread used by native dialogs.</summary>
    internal static void InitializeSystemColors() => InitializeGtk();
}
