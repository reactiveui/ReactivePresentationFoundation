// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Resources;
using MS.Internal.WindowsBase;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the WindowsBase SR resource strings against the dotnet/wpf WindowsBase Resources/Strings.resx.</summary>
public sealed class WindowsBaseResourcesParityTests
{
    /// <summary>The composite format of the only WindowsBase SR string that takes an argument.</summary>
    private const string NotAValidXmlIdText = "'{0}' ID is not a valid XSD ID.";

    /// <summary>The number of keys in the WPF WindowsBase resource set.</summary>
    private const int ExpectedKeyCount = 18;

    /// <summary>Supplies each of the eighteen keys with its accessor and the invariant English text from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.</summary>
    /// <returns>The key, accessor and expected text for each string.</returns>
    public static IEnumerable<(string Key, Func<string> Accessor, string Text)> Entries()
    {
        yield return (nameof(SR.BadSignatureTimeFormatString), static () => SR.BadSignatureTimeFormatString, "Time format string is not valid.");
        yield return (nameof(SR.CannotRemoveSignatureFromReadOnlyFile), static () => SR.CannotRemoveSignatureFromReadOnlyFile, "Cannot remove signature from read-only file.");
        yield return (nameof(SR.CannotSignReadOnlyFile), static () => SR.CannotSignReadOnlyFile, "Cannot sign read-only file.");
        yield return (nameof(SR.CanOnlyCounterSignSignatureParts), static () => SR.CanOnlyCounterSignSignatureParts, "Can only countersign parts with Digital Signature ContentType.");
        yield return (nameof(SR.CertSelectionDialogMessage), static () => SR.CertSelectionDialogMessage, "Select a certificate");
        yield return (nameof(SR.CertSelectionDialogTitle), static () => SR.CertSelectionDialogTitle, "Digital Signature");
        yield return (nameof(SR.DuplicateSignature), static () => SR.DuplicateSignature, "Duplicates not allowed - signature part already exists.");
        yield return (nameof(SR.MultipleSignatureOrigins), static () => SR.MultipleSignatureOrigins, "Multiple signature origin relationships found.");
        yield return (nameof(SR.NoCounterSignUnsignedContainer), static () => SR.NoCounterSignUnsignedContainer, "Cannot countersign an unsigned package.");
        yield return (nameof(SR.NotAValidXmlIdString), static () => SR.NotAValidXmlIdString, NotAValidXmlIdText);
        yield return (nameof(SR.NothingToSign), static () => SR.NothingToSign, "Must specify an item to sign.");
        yield return (nameof(SR.PackageSignatureCorruption), static () => SR.PackageSignatureCorruption, "Signature structures are corrupted in this package.");
        yield return (nameof(SR.PartToSignMissing), static () => SR.PartToSignMissing, "Specified part to sign does not exist.");
        yield return (nameof(SR.SignatureDeleted), static () => SR.SignatureDeleted, "Signature was deleted.");
        yield return (nameof(SR.SignatureObjectIdMustBeUnique), static () => SR.SignatureObjectIdMustBeUnique, "Object identifiers must be unique within the same signature.");
        yield return (
            nameof(SR.SignatureOriginNotFound),
            static () => SR.SignatureOriginNotFound,
            "Relationship was found to the signature origin but the part is missing. Package signature structures are corrupted.");
        yield return (
            nameof(SR.SignaturePackageObjectTagMustBeUnique),
            static () => SR.SignaturePackageObjectTagMustBeUnique,
            "Specified object ID conflicts with predefined Package Object ID.");
        yield return (nameof(SR.UnsupportedHashAlgorithm), static () => SR.UnsupportedHashAlgorithm, "Unsupported hash algorithm specified.");
    }

    /// <summary>Resolves each key through its accessor and through name-based lookup, in the invariant culture.</summary>
    /// <param name="key">The resource name.</param>
    /// <param name="accessor">The accessor that exposes the resource.</param>
    /// <param name="text">The invariant English text from the WPF resource.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Entries))]
    [NotInParallel]
    public async Task EachKeyResolvesToTheInvariantEnglishText(string key, Func<string> accessor, string text)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            await Assert.That(accessor()).IsEqualTo(text);
            await Assert.That(SR.Get(key)).IsEqualTo(text);
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Falls back to the neutral English text for a culture that has no satellite resource.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task UnlocalizedCultureFallsBackToTheNeutralText()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new("fr-FR");
            await Assert.That(SR.CannotSignReadOnlyFile).IsEqualTo("Cannot sign read-only file.");
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Substitutes the argument into the composite format, and leaves braces in the argument literal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task NotAValidXmlIdStringSubstitutesTheArgument()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            await Assert.That(SR.Format(SR.NotAValidXmlIdString, "abc")).IsEqualTo("'abc' ID is not a valid XSD ID.");
            await Assert.That(SR.Get(nameof(SR.NotAValidXmlIdString), "abc")).IsEqualTo("'abc' ID is not a valid XSD ID.");
            await Assert.That(SR.Format(NotAValidXmlIdText, "{1}")).IsEqualTo("'{1}' ID is not a valid XSD ID.");
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Returns the format unchanged when no argument array is supplied, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task FormatWithoutArgumentArrayReturnsTheFormatUnchanged()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            await Assert.That(SR.Format(NotAValidXmlIdText, null)).IsEqualTo(NotAValidXmlIdText);
            await Assert.That(SR.Get(nameof(SR.NotAValidXmlIdString), null)).IsEqualTo(NotAValidXmlIdText);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Holds exactly the eighteen keys of the WPF resource set, with no extra entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceSetHoldsExactlyTheEighteenKeys()
    {
        var manager = new ResourceManager(typeof(SR));
        using var set = manager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: false);
        ArgumentNullException.ThrowIfNull(set);
        var names = new List<string>();
        foreach (DictionaryEntry entry in set)
        {
            names.Add((string)entry.Key);
        }

        var expected = new List<string>();
        foreach (var entry in Entries())
        {
            expected.Add(entry.Key);
        }

        await Assert.That(names.Count).IsEqualTo(ExpectedKeyCount);
        await Assert.That(names).IsEquivalentTo(expected);
    }

    /// <summary>Reports a missing resource name with the exact exception type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownKeyThrowsMissingManifestResourceException()
    {
        await Assert.That(static () => SR.Get("NoSuchWindowsBaseResource"))
            .ThrowsExactly<MissingManifestResourceException>()
            .WithMessageContaining("NoSuchWindowsBaseResource");
    }
}
