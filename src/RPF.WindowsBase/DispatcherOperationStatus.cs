// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Describes the execution state of a dispatcher operation.</summary>
public enum DispatcherOperationStatus
{
    /// <summary>The callback is queued.</summary>
    Pending = 0,
    /// <summary>The callback was cancelled.</summary>
    Aborted = 1,
    /// <summary>The callback has completed.</summary>
    Completed = 2,
    /// <summary>The callback is executing.</summary>
    Executing = 3,
}
