// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows.Interop;

/// <summary>Describes the page that a deployed application shows while it downloads.</summary>
public interface IProgressPage
{
    /// <summary>Gets or sets the name of the application that is downloading.</summary>
    string ApplicationName { get; set; }

    /// <summary>Gets or sets the path of the deployment that is downloading.</summary>
    Uri DeploymentPath { get; set; }

    /// <summary>Gets or sets the name of the publisher of the application.</summary>
    string PublisherName { get; set; }

    /// <summary>Gets or sets the callback that refreshes the download.</summary>
    DispatcherOperationCallback RefreshCallback { get; set; }

    /// <summary>Gets or sets the callback that stops the download.</summary>
    DispatcherOperationCallback StopCallback { get; set; }

    /// <summary>Reports the progress of the download.</summary>
    /// <param name="bytesDownloaded">The number of bytes downloaded so far.</param>
    /// <param name="bytesTotal">The total number of bytes to download.</param>
    void UpdateProgress(long bytesDownloaded, long bytesTotal);
}
