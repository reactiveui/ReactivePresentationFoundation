// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Specifies the direction of a routed event through an element tree.</summary>
public enum RoutingStrategy
{
    /// <summary>Routes from the root toward the source.</summary>
    Tunnel,

    /// <summary>Routes from the source toward the root.</summary>
    Bubble,

    /// <summary>Delivers the event only to its source element.</summary>
    Direct,
}
