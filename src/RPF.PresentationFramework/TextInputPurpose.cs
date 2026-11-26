// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation;

/// <summary>Tells the input method what kind of text a control takes.</summary>
public enum TextInputPurpose
{
    /// <summary>Free-form text.</summary>
    Normal = 0,

    /// <summary>Digits only.</summary>
    Digits = 1,

    /// <summary>A number, which may have a sign and a decimal separator.</summary>
    Number = 2,

    /// <summary>A telephone number.</summary>
    Phone = 3,

    /// <summary>A web address.</summary>
    Url = 4,

    /// <summary>An email address.</summary>
    Email = 5,

    /// <summary>A password.</summary>
    Password = 6,

    /// <summary>Letters only.</summary>
    Alpha = 7,

    /// <summary>The name of a person.</summary>
    Name = 8,

    /// <summary>A personal identification number, which is digits that are hidden.</summary>
    Pin = 9,

    /// <summary>A date.</summary>
    Date = 10,

    /// <summary>A time.</summary>
    Time = 11,

    /// <summary>A date and a time.</summary>
    DateTime = 12,
}
