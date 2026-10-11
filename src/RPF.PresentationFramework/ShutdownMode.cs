// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the condition that shuts down an application.</summary>
[global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2313", Justification = "Canonical WPF metadata specifies Byte enum storage.")]
public enum ShutdownMode : byte
{
    /// <summary>Shuts down when the last window closes.</summary>
    OnLastWindowClose,
    /// <summary>Shuts down when the main window closes.</summary>
    OnMainWindowClose,
    /// <summary>Shuts down only when Shutdown is called.</summary>
    OnExplicitShutdown,
}
