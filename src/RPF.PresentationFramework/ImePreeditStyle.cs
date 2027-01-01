// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Describes how an input method wants a clause of the composition text to be drawn, as the IMM attribute values of WPF do.</summary>
public enum ImePreeditStyle
{
    /// <summary>The clause is being typed and has not been converted.</summary>
    Input = 0,

    /// <summary>The clause is converted and is the one that the user is working on.</summary>
    TargetConverted = 1,

    /// <summary>The clause is converted.</summary>
    Converted = 2,

    /// <summary>The clause is not converted and is the one that the user is working on.</summary>
    TargetNotConverted = 3,

    /// <summary>The clause is in error.</summary>
    InputError = 4,

    /// <summary>The clause is converted and was fixed by the input method; WPF draws no line under it.</summary>
    FixedConverted = 5,

    /// <summary>The text service requests a dashed underline.</summary>
    Dashed = 6,

    /// <summary>The text service requests a wavy underline.</summary>
    Squiggle = 7,
}
