// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Aot.Generators;

/// <summary>How a registration statement is written.</summary>
internal enum RegistrationMode
{
    /// <summary>The owner initializer of the type runs.</summary>
    Initializer,

    /// <summary>The type registers its converter.</summary>
    Converter,

    /// <summary>The type registers its converter, except an enum, which registers a typed value table.</summary>
    EnumTables,
}
