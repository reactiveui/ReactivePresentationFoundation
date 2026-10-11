// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Describes the execution state of a dispatcher operation.</summary>
public enum DispatcherOperationStatus
{
    /// <summary>The callback is queued.</summary>
    Pending,
    /// <summary>The callback was cancelled.</summary>
    Aborted,
    /// <summary>The callback is executing.</summary>
    Executing,
    /// <summary>The callback has completed.</summary>
    Completed
}
