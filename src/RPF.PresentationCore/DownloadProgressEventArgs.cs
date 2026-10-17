// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Provides progress information for a download.</summary>
public class DownloadProgressEventArgs : EventArgs
{
    /// <summary>Stores the reported progress value.</summary>
    private readonly int _percentComplete;

    /// <summary>Initializes a new instance of the <see cref="DownloadProgressEventArgs"/> class.</summary>
    /// <param name="percentComplete">The reported progress value.</param>
    internal DownloadProgressEventArgs(int percentComplete) => _percentComplete = percentComplete;

    /// <summary>Gets the reported download progress.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST1420", Justification = "Explicit storage preserves canonical getter metadata.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Style", "SST2241", Justification = "Explicit storage preserves canonical getter metadata.")]
    public int Progress => _percentComplete;
}
