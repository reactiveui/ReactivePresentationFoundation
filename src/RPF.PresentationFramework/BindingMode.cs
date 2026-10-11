// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Describes source and target synchronization.</summary>
public enum BindingMode
{
    /// <summary>Updates both source and target.</summary>
    TwoWay,
    /// <summary>Updates the target when the source changes.</summary>
    OneWay,
    /// <summary>Updates the target once per source context.</summary>
    OneTime,
    /// <summary>Updates the source when the target changes.</summary>
    OneWayToSource,
    /// <summary>Uses the target property's default behavior.</summary>
    Default
}
