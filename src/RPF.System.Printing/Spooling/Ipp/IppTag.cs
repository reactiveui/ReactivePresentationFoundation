// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing.Spooling.Ipp;

/// <summary>The tags of the Internet Printing Protocol encoding (RFC 8010): the delimiters of attribute groups and the types of values.</summary>
internal enum IppTag
{
    /// <summary>No tag.</summary>
    None = 0x00,

    /// <summary>Starts the operation attributes.</summary>
    OperationGroup = 0x01,

    /// <summary>Starts the attributes of a job.</summary>
    JobGroup = 0x02,

    /// <summary>Ends the attributes.</summary>
    End = 0x03,

    /// <summary>Starts the attributes of a printer.</summary>
    PrinterGroup = 0x04,

    /// <summary>Starts the attributes the receiver does not support.</summary>
    UnsupportedGroup = 0x05,

    /// <summary>A value the receiver does not support.</summary>
    Unsupported = 0x10,

    /// <summary>A value that is not known.</summary>
    Unknown = 0x12,

    /// <summary>An attribute without a value.</summary>
    NoValue = 0x13,

    /// <summary>A whole number.</summary>
    Integer = 0x21,

    /// <summary>A truth value.</summary>
    Boolean = 0x22,

    /// <summary>An enumeration value.</summary>
    Enum = 0x23,

    /// <summary>A string of bytes.</summary>
    OctetString = 0x30,

    /// <summary>A date and time.</summary>
    DateTime = 0x31,

    /// <summary>A resolution.</summary>
    Resolution = 0x32,

    /// <summary>A range of whole numbers.</summary>
    Range = 0x33,

    /// <summary>Starts a collection.</summary>
    BeginCollection = 0x34,

    /// <summary>Text with its language.</summary>
    TextWithLanguage = 0x35,

    /// <summary>A name with its language.</summary>
    NameWithLanguage = 0x36,

    /// <summary>Ends a collection.</summary>
    EndCollection = 0x37,

    /// <summary>Plain text.</summary>
    Text = 0x41,

    /// <summary>A name.</summary>
    Name = 0x42,

    /// <summary>A keyword.</summary>
    Keyword = 0x44,

    /// <summary>A URI.</summary>
    Uri = 0x45,

    /// <summary>A URI scheme.</summary>
    UriScheme = 0x46,

    /// <summary>A character set.</summary>
    Charset = 0x47,

    /// <summary>A natural language.</summary>
    Language = 0x48,

    /// <summary>A media type.</summary>
    MimeType = 0x49,

    /// <summary>The name of a member of a collection.</summary>
    MemberName = 0x4A,
}
