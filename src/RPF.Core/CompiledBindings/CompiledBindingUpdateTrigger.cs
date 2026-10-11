// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Core.CompiledBindings;

/// <summary>Specifies an already resolved source-update policy.</summary>
public enum CompiledBindingUpdateTrigger
{
    /// <summary>Writes accepted target edits immediately.</summary>
    PropertyChanged,
    /// <summary>Writes target edits when focus leaves the target.</summary>
    LostFocus,
    /// <summary>Writes only on an explicit update.</summary>
    Explicit,
}
