// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.IO.Packaging;

/// <summary>Reports that the XML signature classes, which depend on runtime algorithm discovery and dynamic code, cannot be used.</summary>
/// <remarks>
/// The signature classes of System.Security.Cryptography.Xml create algorithm and transform implementations by name and
/// compile XSLT transforms, so they are not available in a trimmed or Native AOT application. Callers check
/// <c>RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled</c> and <c>RuntimeFeature.IsDynamicCodeSupported</c> before using them.
/// </remarks>
internal static class SignatureXmlSupport
{
    /// <summary>Creates the exception that reports the unavailable XML signature support.</summary>
    /// <returns>The exception to throw.</returns>
    internal static NotSupportedException Unavailable() =>
        new("Package digital signatures need RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled and dynamic code, which this application does not have.");
}
