// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
using System.Globalization;
using System.Resources;

namespace MS.Internal.WindowsBase;

/// <summary>Provides the WindowsBase resource strings, read from the embedded <c>Resources/SR.resx</c> resource.</summary>
internal static class SR
{
    /// <summary>Reads the strings from the manifest resource generated from <c>Resources/SR.resx</c>, which is named after this type.</summary>
    private static readonly ResourceManager _resourceManager = new(typeof(SR));

    /// <summary>Gets the message for a time format string that is not valid.</summary>
    internal static string BadSignatureTimeFormatString => Get(nameof(BadSignatureTimeFormatString));

    /// <summary>Gets the message for removing a signature from a read-only file.</summary>
    internal static string CannotRemoveSignatureFromReadOnlyFile => Get(nameof(CannotRemoveSignatureFromReadOnlyFile));

    /// <summary>Gets the message for signing a read-only file.</summary>
    internal static string CannotSignReadOnlyFile => Get(nameof(CannotSignReadOnlyFile));

    /// <summary>Gets the message for countersigning parts that do not carry the digital signature content type.</summary>
    internal static string CanOnlyCounterSignSignatureParts => Get(nameof(CanOnlyCounterSignSignatureParts));

    /// <summary>Gets the message shown in the certificate selection dialog.</summary>
    internal static string CertSelectionDialogMessage => Get(nameof(CertSelectionDialogMessage));

    /// <summary>Gets the title of the certificate selection dialog.</summary>
    internal static string CertSelectionDialogTitle => Get(nameof(CertSelectionDialogTitle));

    /// <summary>Gets the message for a signature part that already exists.</summary>
    internal static string DuplicateSignature => Get(nameof(DuplicateSignature));

    /// <summary>Gets the message for more than one signature origin relationship in a package.</summary>
    internal static string MultipleSignatureOrigins => Get(nameof(MultipleSignatureOrigins));

    /// <summary>Gets the message for countersigning an unsigned package.</summary>
    internal static string NoCounterSignUnsignedContainer => Get(nameof(NoCounterSignUnsignedContainer));

    /// <summary>Gets the message for an ID that is not a valid XSD ID. The <c>{0}</c> placeholder is the ID.</summary>
    internal static string NotAValidXmlIdString => Get(nameof(NotAValidXmlIdString));

    /// <summary>Gets the message for signing without an item to sign.</summary>
    internal static string NothingToSign => Get(nameof(NothingToSign));

    /// <summary>Gets the message for signature structures that are corrupted in a package.</summary>
    internal static string PackageSignatureCorruption => Get(nameof(PackageSignatureCorruption));

    /// <summary>Gets the message for a part to sign that does not exist.</summary>
    internal static string PartToSignMissing => Get(nameof(PartToSignMissing));

    /// <summary>Gets the message for a signature that was deleted.</summary>
    internal static string SignatureDeleted => Get(nameof(SignatureDeleted));

    /// <summary>Gets the message for object identifiers that are not unique within a signature.</summary>
    internal static string SignatureObjectIdMustBeUnique => Get(nameof(SignatureObjectIdMustBeUnique));

    /// <summary>Gets the message for a signature origin relationship whose part is missing.</summary>
    internal static string SignatureOriginNotFound => Get(nameof(SignatureOriginNotFound));

    /// <summary>Gets the message for an object ID that conflicts with a predefined package object ID.</summary>
    internal static string SignaturePackageObjectTagMustBeUnique => Get(nameof(SignaturePackageObjectTagMustBeUnique));

    /// <summary>Gets the message for an unsupported hash algorithm.</summary>
    internal static string UnsupportedHashAlgorithm => Get(nameof(UnsupportedHashAlgorithm));

    /// <summary>Gets the resource string with the given name in the current UI culture.</summary>
    /// <param name="name">The resource name.</param>
    /// <returns>The resource string.</returns>
    /// <exception cref="MissingManifestResourceException">The resource does not exist.</exception>
    internal static string Get(string name) =>
        _resourceManager.GetString(name, CultureInfo.CurrentUICulture)
        ?? throw new MissingManifestResourceException($"Resource '{name}' was not found.");

    /// <summary>Gets the resource string with the given name and formats it with the given arguments.</summary>
    /// <param name="name">The resource name.</param>
    /// <param name="args">The values to insert into the composite format string, or null to return the format unchanged.</param>
    /// <returns>The formatted resource string.</returns>
    internal static string Get(string name, params object?[]? args) => Format(Get(name), args);

    /// <summary>Formats a resource string with the current culture.</summary>
    /// <param name="format">The composite format string.</param>
    /// <param name="args">The values to insert into the composite format string, or null to return the format unchanged.</param>
    /// <returns>The formatted string.</returns>
    internal static string Format(string format, params object?[]? args) =>
        args is null ? format : string.Format(CultureInfo.CurrentCulture, format, args);
}
