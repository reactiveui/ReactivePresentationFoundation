// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>Represents only a process newly created by the experiment runner.</summary>
internal interface IFolderShutdownChild : IDisposable
{
    /// <summary>Gets the code after the owned process exits.</summary>
    int ExitCode { get; }

    /// <summary>Waits asynchronously for the owned process.</summary>
    /// <param name="cancellationToken">Cancels the wait, without attaching to another process.</param>
    /// <returns>The process-exit observation.</returns>
    Task WaitAsync(CancellationToken cancellationToken);

    /// <summary>Terminates only this newly owned experiment process.</summary>
    void Terminate();
}
