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
}
