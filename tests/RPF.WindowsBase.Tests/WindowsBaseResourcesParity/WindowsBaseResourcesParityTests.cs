// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Resources;
using MS.Internal.WindowsBase;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the WindowsBase SR resource strings against the dotnet/wpf WindowsBase Resources/Strings.resx, and the lookup behaviour of SR against native WPF.</summary>
public sealed class WindowsBaseResourcesParityTests
{
    /// <summary>The composite format of the only WindowsBase SR string that takes an argument.</summary>
    private const string NotAValidXmlIdText = "'{0}' ID is not a valid XSD ID.";

    /// <summary>The resource name of the SR string that takes an argument.</summary>
    private const string NotAValidXmlIdKey = nameof(SR.NotAValidXmlIdString);

    /// <summary>A resource name that no WindowsBase resource has.</summary>
    private const string UnknownKey = "NoSuchWindowsBaseResource";

    /// <summary>The message of the exception that names the format parameter.</summary>
    private const string FormatParameterMessage = "(Parameter 'format')";

    /// <summary>A single null argument, which formats as empty text.</summary>
    private static readonly object?[] NullArgument = [null];

    /// <summary>Supplies each referenced key with its invariant English text, from the WPF reference.</summary>
    /// <returns>The key and text for each string.</returns>
    public static IEnumerable<(string Key, string Text)> Entries() => WindowsBaseWpfStringsReference.Entries;

    /// <summary>Resolves each key through its SR property and through name-based lookup, in the invariant culture.</summary>
    /// <param name="key">The resource name.</param>
    /// <param name="text">The invariant English text from the WPF reference.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [MethodDataSource(nameof(Entries))]
    [NotInParallel]
    public async Task EachKeyResolvesToTheInvariantEnglishText(string key, string text)
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            await Assert.That(ReadProperty(key)).IsEqualTo(text);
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
            await Assert.That(SR.Get(NotAValidXmlIdKey, "abc")).IsEqualTo("'abc' ID is not a valid XSD ID.");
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
            await Assert.That(SR.Get(NotAValidXmlIdKey, null)).IsEqualTo(NotAValidXmlIdText);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Returns null for an unknown or empty name, and for an unknown name without arguments, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [NotInParallel]
    public async Task UnknownAndEmptyNamesReturnNullAsWpfDoes()
    {
        var previous = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            await Assert.That(SR.Get(UnknownKey)).IsNull();
            await Assert.That(SR.Get(UnknownKey, null)).IsNull();
            await Assert.That(SR.Get(string.Empty)).IsNull();
            await Assert.That(SR.Get(string.Empty, null)).IsNull();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }

    /// <summary>Throws for an unknown name with arguments, because the null format cannot be formatted, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownNameWithArgumentsThrowsArgumentNullExceptionForFormat()
    {
        await Assert.That(static () => SR.Get(UnknownKey, "abc"))
            .ThrowsExactly<ArgumentNullException>()
            .WithMessageContaining(FormatParameterMessage);
        await Assert.That(static () => SR.Get(string.Empty, "abc"))
            .ThrowsExactly<ArgumentNullException>()
            .WithMessageContaining(FormatParameterMessage);
    }

    /// <summary>Throws for a null name, with or without arguments, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullNameThrowsArgumentNullExceptionForName()
    {
        await Assert.That(static () => SR.Get(null))
            .ThrowsExactly<ArgumentNullException>()
            .WithMessageContaining("(Parameter 'name')");
        await Assert.That(static () => SR.Get(null, "abc"))
            .ThrowsExactly<ArgumentNullException>()
            .WithMessageContaining("(Parameter 'name')");
    }

    /// <summary>Returns null for a null format without arguments, and throws for a null format with arguments, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullFormatReturnsNullWithoutArgumentsAndThrowsWithThem()
    {
        await Assert.That(SR.Format(null, null)).IsNull();
        await Assert.That(static () => SR.Format(null, "abc"))
            .ThrowsExactly<ArgumentNullException>()
            .WithMessageContaining(FormatParameterMessage);
    }

    /// <summary>An empty argument array leaves a placeholder without a value, which throws, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyArgumentArrayThrowsFormatExceptionForAPlaceholder()
    {
        await Assert.That(static () => SR.Get(NotAValidXmlIdKey, []))
            .ThrowsExactly<FormatException>();
    }

    /// <summary>A null argument formats as empty text, and arguments beyond the placeholders are ignored, as WPF does.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullArgumentFormatsAsEmptyTextAndExtraArgumentsAreIgnored()
    {
        await Assert.That(SR.Get(NotAValidXmlIdKey, NullArgument)).IsEqualTo("'' ID is not a valid XSD ID.");
        await Assert.That(SR.Get(NotAValidXmlIdKey, "a", "b")).IsEqualTo("'a' ID is not a valid XSD ID.");
    }

    /// <summary>Holds exactly the keys of the WPF reference, with no extra entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ResourceSetHoldsExactlyTheReferenceKeys()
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
        foreach (var entry in WindowsBaseWpfStringsReference.Entries)
        {
            expected.Add(entry.Key);
        }

        await Assert.That(names.Count).IsEqualTo(expected.Count);
        await Assert.That(names).IsEquivalentTo(expected);
    }

    /// <summary>Reads the string property of SR that has the given resource name.</summary>
    /// <param name="key">The property name, which is the resource name.</param>
    /// <returns>The value of the property.</returns>
    private static string ReadProperty(string key) =>
        typeof(SR).GetProperty(key, BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null) as string
        ?? throw new InvalidOperationException($"SR has no string property '{key}'.");
}
