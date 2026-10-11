// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>The caller lifetime exercised by an isolated chooser.</summary>
internal enum FolderDispatcherScenario
{
    /// <summary>A chooser owned by the application dispatcher.</summary>
    Owned,

    /// <summary>An ownerless chooser on the application dispatcher.</summary>
    Ownerless,

    /// <summary>An ownerless chooser on a separate caller without Dispatcher.Run.</summary>
    DirectCaller,

    /// <summary>An ownerless chooser after its separate caller dispatcher has finished.</summary>
    FinishedCaller,
}
