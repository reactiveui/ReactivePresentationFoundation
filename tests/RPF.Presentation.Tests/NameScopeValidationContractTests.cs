// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF-compatible NameScope metadata and identifier validation behavior.</summary>
public sealed class NameScopeValidationContractTests
{
    /// <summary>The exact WPF empty-name error.</summary>
    private const string EmptyName = "Name cannot be an empty string.";

    /// <summary>A name that starts with a decimal digit.</summary>
    private const string InvalidIdentifierName = "1bad";

    /// <summary>A name that starts with a modifier letter.</summary>
    private const string ModifierLetterName = "ʰname";

    /// <summary>A name used to verify idempotent registration and duplicate rejection.</summary>
    private const string SameName = "same";

    /// <summary>A name absent from the namescope.</summary>
    private const string MissingNameValue = "missing";

    /// <summary>The exact WPF duplicate-name error.</summary>
    private const string DuplicateName = "Cannot register duplicate Name 'same' in this scope.";

    /// <summary>The exact WPF missing-name error.</summary>
    private const string MissingName = "'missing' Name is not found.";

    /// <summary>The WPF assembly identity recorded by TypeForwardedFrom.</summary>
    private const string LegacyAssemblyName = "PresentationFramework, Version=3.5.0.0, Culture=neutral, PublicKeyToken=31bf3856ad364e35";

    /// <summary>The number of mappings after idempotent registration.</summary>
    private const int SingleNameCount = 1;

    /// <summary>Verifies the legacy forwarding identity and hidden serialization metadata.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task PublishesWpfCompatibilityMetadata()
    {
        var forwardedFrom = typeof(NameScope).GetCustomAttribute<System.Runtime.CompilerServices.TypeForwardedFromAttribute>()!;
        var getter = typeof(NameScope).GetMethod(nameof(NameScope.GetNameScope))!;
        var serialization = getter.GetCustomAttribute<DesignerSerializationVisibilityAttribute>()!;

        await Assert.That(forwardedFrom.AssemblyFullName).IsEqualTo(LegacyAssemblyName);
        await Assert.That(serialization.Visibility).IsEqualTo(DesignerSerializationVisibility.Hidden);
    }

    /// <summary>Verifies accepted Unicode categories and rejection of an initial modifier letter.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task AcceptsWpfIdentifierCategories()
    {
        var scope = new NameScope();
        var element = new object();
        string[] names = ["A", "a", "ǅ", "あ", "Ⅻ", "A\u0301", "A\u0903", "Aʰ", "A٢", "_name"];

        foreach (var name in names)
        {
            scope.RegisterName(name, element);
        }

        var failure = await Assert.That(() => scope.RegisterName(ModifierLetterName, new())).Throws<ArgumentException>();
        await Assert.That(scope.Count).IsEqualTo(names.Length);
        await Assert.That(failure!.Message).IsEqualTo($"'{ModifierLetterName}' name is not valid for identifier.");
        await Assert.That(failure.ParamName).IsNull();
    }

    /// <summary>Verifies empty, invalid, duplicate, and missing-name exception contracts.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UsesWpfNameErrorsWithoutParameterNames()
    {
        var scope = new NameScope();
        var element = new object();

        await AssertArgumentException(() => scope.RegisterName(string.Empty, element), EmptyName);
        await AssertArgumentException(() => scope.UnregisterName(string.Empty), EmptyName);
        await AssertArgumentException(
            () => scope.RegisterName(InvalidIdentifierName, element),
            $"'{InvalidIdentifierName}' name is not valid for identifier.");

        scope.RegisterName(SameName, element);
        await AssertArgumentException(() => scope.RegisterName(SameName, new()), DuplicateName);
        await AssertArgumentException(() => scope.UnregisterName(MissingNameValue), MissingName);
        scope.RegisterName(SameName, element);
        await Assert.That(scope.Count).IsEqualTo(SingleNameCount);
    }

    /// <summary>Verifies null checks precede name validation and FindName keeps null-name behavior.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task PreservesNullChecksAndNullLookup()
    {
        var scope = new NameScope();
        var nullName = await Assert.That(() => scope.RegisterName(null!, null!)).Throws<ArgumentNullException>();
        var nullElement = await Assert.That(() => scope.RegisterName(string.Empty, null!)).Throws<ArgumentNullException>();
        var nullUnregister = await Assert.That(() => scope.UnregisterName(null!)).Throws<ArgumentNullException>();

        await Assert.That(nullName!.ParamName).IsEqualTo("name");
        await Assert.That(nullElement!.ParamName).IsEqualTo("scopedElement");
        await Assert.That(nullUnregister!.ParamName).IsEqualTo("name");
        await Assert.That(scope.FindName(null!)).IsNull();
    }

    /// <summary>Asserts an ArgumentException's exact WPF message and absent parameter name.</summary>
    /// <param name="action">The operation expected to fail.</param>
    /// <param name="message">The expected message.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertArgumentException(Action action, string message)
    {
        var failure = await Assert.That(action).Throws<ArgumentException>();
        await Assert.That(failure!.Message).IsEqualTo(message);
        await Assert.That(failure!.ParamName).IsNull();
    }
}
