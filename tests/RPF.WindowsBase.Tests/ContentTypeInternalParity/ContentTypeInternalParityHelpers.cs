// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using MS.Internal;

namespace RPF.WindowsBase.Tests;

/// <summary>Shared helpers for the internal content type parity tests.</summary>
internal static class ContentTypeInternalParityHelpers
{
    /// <summary>The WPF message for a content type with leading or trailing linear white space.</summary>
    internal const string LeadingTrailingLwsMessage = "ContentType string cannot have leading/trailing Linear White Spaces [LWS - RFC 2616].";

    /// <summary>The WPF message for a content type that is not in type/subtype form.</summary>
    internal const string InvalidTypeSubTypeMessage = "ContentType string is not valid. Expected format is type/subtype.";

    /// <summary>The WPF message for a semicolon that is not followed by a parameter=value pair.</summary>
    internal const string ExpectingParameterValuePairsMessage = "';' must be followed by parameter=value pair.";

    /// <summary>The WPF message for a parameter that is not in parameter=value form.</summary>
    internal const string InvalidParameterValuePairMessage = "Parameter and value pair is not valid. Expected form is parameter=value.";

    /// <summary>The WPF message for a token that is not valid.</summary>
    internal const string InvalidTokenMessage = "A token is not valid. Refer to RFC 2616 for correct grammar of content types.";

    /// <summary>The WPF message for a parameter value that is neither a token nor a quoted string.</summary>
    internal const string InvalidParameterValueMessage = "Parameter value must be a valid token or a quoted string as per RFC 2616.";

    /// <summary>The WPF message for a carriage return without a line feed.</summary>
    internal const string InvalidLinearWhiteSpaceCharacterMessage = "A Linear White Space character is not valid.";

    /// <summary>The WPF message for parameter=value pairs that are not separated by a semicolon.</summary>
    internal const string ExpectingSemicolonMessage = "Semicolon separator is required between two valid parameter=value pairs.";

    /// <summary>Lists the parameter pairs of a content type in enumeration order, as name=value strings.</summary>
    /// <param name="contentType">The content type to enumerate.</param>
    /// <returns>The pairs, in order.</returns>
    internal static string[] ParameterPairs(ContentType contentType)
    {
        var pairs = new List<string>();
        var enumerator = contentType.ParameterValuePairs;
        while (enumerator.MoveNext())
        {
            pairs.Add($"{enumerator.Current.Key}={enumerator.Current.Value}");
        }

        return pairs.ToArray();
    }
}
