// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Input;

/// <summary>Holds the optional source of intermediate pointer positions of the host. This type is an RPF addition that has no WPF counterpart.</summary>
public static class HostMouseHistory
{
    /// <summary>Gets or sets the host source of pointer positions; when null, <c>Mouse.GetIntermediatePoints</c> answers with the positions the framework dispatched.</summary>
    public static IHostMouseHistory? Provider { get; set; }
}
