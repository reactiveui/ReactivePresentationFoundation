// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Identifies a dispatcher queue rejection without changing its exception type.</summary>
internal static class DispatcherShutdownMarker
{
    /// <summary>The exception data key set when a stopped dispatcher rejects queued work.</summary>
    internal const string DataKey = "RPF.Dispatcher.ShutdownRejected";
}
