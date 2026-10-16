// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Threading;

/// <summary>Runs the main dispatcher frame on the current thread.</summary>
public sealed partial class Dispatcher
{
    /// <summary>Pushes the main execution frame on the current dispatcher's event queue.</summary>
    public static void Run() => PushFrame(new());
}
