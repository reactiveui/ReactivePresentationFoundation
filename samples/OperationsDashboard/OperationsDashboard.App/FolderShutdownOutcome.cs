// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace OperationsDashboard.App;

/// <summary>The actual outcome of an isolated chooser experiment.</summary>
internal enum FolderShutdownOutcome
{
    /// <summary>The isolated instance exited normally.</summary>
    Completed,
    /// <summary>The isolated instance failed or did not produce a receipt.</summary>
    Failed,
    /// <summary>The parent deadline stopped the isolated instance.</summary>
    TimeLimit,
    /// <summary>The workspace requested that its isolated instance stop.</summary>
    Stopped,
}
