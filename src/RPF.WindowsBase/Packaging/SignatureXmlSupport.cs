// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.IO.Packaging;

/// <summary>Reports XML signature algorithms that RPF does not implement.</summary>
/// <remarks>
/// RPF implements the digests, signature methods and canonicalization that OPC uses without runtime algorithm discovery.
/// Only an algorithm registered by the application through <c>CryptoConfig</c> needs reflection, as in WPF.
/// </remarks>
internal static class SignatureXmlSupport
{
    /// <summary>Creates the exception that reports an algorithm that cannot be used without runtime discovery.</summary>
    /// <param name="algorithm">The algorithm URI or name.</param>
    /// <returns>The exception to throw.</returns>
    internal static NotSupportedException UnsupportedAlgorithm(string algorithm) =>
        new($"The XML signature algorithm '{algorithm}' is not implemented by RPF, and application-registered algorithms need RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled and dynamic code.");

    /// <summary>Creates the exception that reports an XML signature operation that needs reflection and dynamic code.</summary>
    /// <param name="operation">The operation that is not available, such as creating a signature.</param>
    /// <returns>The exception to throw.</returns>
    internal static NotSupportedException ReflectionRequired(string operation) =>
        new(
            $"{operation} needs RPF.RuntimeTypeRegistry.ReflectionFallbackEnabled and dynamic code, " +
            "because the XML signature classes of System.Security.Cryptography.Xml are not trim or Native AOT compatible.");
}
