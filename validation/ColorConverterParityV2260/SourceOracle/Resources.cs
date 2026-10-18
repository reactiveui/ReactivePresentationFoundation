// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Literal English strings extracted from retained v10.0.13 PresentationCore.Strings.resx.
global using System.Diagnostics;

internal static class SR
{
    internal const string General_BadType = "The object passed to '{0}' is not a valid type.";
    internal const string Parsers_IllegalToken = "Token is not valid.";
    internal const string TokenizerHelperEmptyToken = "Empty token encountered at position {0} while parsing '{1}'.";
    internal const string TokenizerHelperExtraDataEncountered = "Extra data encountered at position {0} while parsing '{1}'.";
    internal const string TokenizerHelperMissingEndQuote = "Missing end quote encountered while parsing '{0}'.";
    internal const string TokenizerHelperPrematureStringTermination = "Premature string termination encountered while parsing '{0}'.";
    internal static string Format(string format, params object[] args) => string.Format(System.Globalization.CultureInfo.CurrentCulture, format, args);
}
