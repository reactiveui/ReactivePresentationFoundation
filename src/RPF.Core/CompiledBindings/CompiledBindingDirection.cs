// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Specifies an already resolved compiled-binding transfer direction.</summary>
public enum CompiledBindingDirection
{
    /// <summary>Transfers source notifications to the target.</summary>
    OneWay,
    /// <summary>Transfers in both directions.</summary>
    TwoWay,
    /// <summary>Transfers once for each source root.</summary>
    OneTime,
    /// <summary>Transfers target edits to the source.</summary>
    OneWayToSource,
}
