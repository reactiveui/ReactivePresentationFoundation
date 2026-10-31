// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace MS.Internal;

/// <summary>Exception messages of the content-type parser, matching the WPF WindowsBase resource strings.</summary>
internal static class ContentTypeMessages
{
    /// <summary>Message for a content type that starts or ends with a linear white space character.</summary>
    internal const string ContentTypeCannotHaveLeadingTrailingLWS = "ContentType string cannot have leading/trailing Linear White Spaces [LWS - RFC 2616].";

    /// <summary>Message for a content type that does not have exactly one slash between type and subtype.</summary>
    internal const string InvalidTypeSubType = "ContentType string is not valid. Expected format is type/subtype.";

    /// <summary>Message for a semicolon that is not followed by a parameter=value pair.</summary>
    internal const string ExpectingParameterValuePairs = "';' must be followed by parameter=value pair.";

    /// <summary>Message for a parameter that has no name or no value.</summary>
    internal const string InvalidParameterValuePair = "Parameter and value pair is not valid. Expected form is parameter=value.";

    /// <summary>Message for a type, subtype, or parameter name that is not a valid token.</summary>
    internal const string InvalidToken = "A token is not valid. Refer to RFC 2616 for correct grammar of content types.";

    /// <summary>Message for a parameter value that is neither a valid token nor a valid quoted string.</summary>
    internal const string InvalidParameterValue = "Parameter value must be a valid token or a quoted string as per RFC 2616.";

    /// <summary>Message for a carriage return that is not accompanied by a line feed.</summary>
    internal const string InvalidLinearWhiteSpaceCharacter = "A Linear White Space character is not valid.";

    /// <summary>Message for two parameter=value pairs that are not separated by a semicolon.</summary>
    internal const string ExpectingSemicolon = "Semicolon separator is required between two valid parameter=value pairs.";
}
