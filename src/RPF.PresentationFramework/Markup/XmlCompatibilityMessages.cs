// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

using System.Globalization;

namespace System.Windows.Markup;

/// <summary>Supplies the pinned WPF XML compatibility diagnostic strings.</summary>
internal static class XmlCompatibilityMessages
{
    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRUnknownCompatElement = "Unrecognized Compatibility element '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidACChild = "'{0}' element is not a valid child of AlternateContent. Only Choice and Fallback elements are valid children of an AlternateContent element.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRChoiceNotFound = "AlternateContent must contain one or more Choice elements.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRCompatCycle = "There is a cycle of XML compatibility definitions, such that namespace '{0}' overrides itself. " +
        "This could be due to inconsistent XmlnsCompatibilityAttributes in different assemblies. Please change the definitions to eliminate this cycle.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidFormat = "'{0}' format is not valid.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRUndefinedPrefix = "'{0}' prefix is not defined.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidXMLName = "'{0}' attribute value is not a valid XML name.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRUnknownCompatAttrib = "Unrecognized compatibility attribute '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRChoiceOnlyInAC = "Choice is valid only in AlternateContent.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRChoiceAfterFallback = "Choice cannot follow a Fallback.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRRequiresAttribNotFound = "Choice must contain Requires attribute.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidRequiresAttribute = "Requires attribute must contain a valid namespace prefix.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidAttribInElement = "'{0}' attribute is not valid for '{1}' element.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRFallbackOnlyInAC = "Fallback is valid only in AlternateContent.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRMultipleFallbackFound = "AlternateContent must contain only one Fallback element.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRMustUnderstandFailed = "MustUnderstand condition failed on namespace '{0}'";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRNSProcessContentNotIgnorable = "'{0}' namespace cannot process content; it must be declared Ignorable first.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRNSPreserveNotIgnorable = "'{0}' namespace cannot preserve items; it must be declared Ignorable first.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRDuplicateWildcardProcessContent = "Duplicate wildcard ProcessContent declaration for namespace '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRDuplicateProcessContent = "Duplicate ProcessContent declaration for element '{1}' in namespace '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidProcessContent = "Cannot have both a specific and a wildcard ProcessContent declaration for namespace '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRDuplicateWildcardPreserve = "Duplicate wildcard Preserve declaration for namespace '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRDuplicatePreserve = "Duplicate Preserve declaration for element {1} in namespace '{0}'.";

    /// <summary>The pinned WPF compatibility diagnostic.</summary>
    internal const string XCRInvalidPreserve = "Cannot have both a specific and a wildcard Preserve declaration for namespace '{0}'.";

    /// <summary>Formats a pinned compatibility diagnostic.</summary>
    /// <param name="format">The diagnostic format.</param>
    /// <param name="argument">The format argument.</param>
    /// <returns>The formatted diagnostic.</returns>
    internal static string Format(string format, object argument) => string.Format(CultureInfo.InvariantCulture, format, argument);
}
