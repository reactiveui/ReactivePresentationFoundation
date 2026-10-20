// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

/// <summary>Provides the automation events raised by UI elements.</summary>
public static class AutomationElementIdentifiers
{
    /// <summary>Identifies the event raised when asynchronously loaded content reports progress.</summary>
    public static readonly AutomationEvent AsyncContentLoadedEvent = new(30_001, nameof(AsyncContentLoadedEvent));
}
