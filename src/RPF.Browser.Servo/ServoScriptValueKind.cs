// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Browser.Servo;

/// <summary>The supported JavaScript primitive types.</summary>
public enum ServoScriptValueKind
{
    /// <summary>JavaScript undefined.</summary>
    Undefined,
    /// <summary>JavaScript null.</summary>
    Null,
    /// <summary>A Boolean.</summary>
    Boolean,
    /// <summary>A double precision number.</summary>
    Number,
    /// <summary>A string.</summary>
    Text,
}
