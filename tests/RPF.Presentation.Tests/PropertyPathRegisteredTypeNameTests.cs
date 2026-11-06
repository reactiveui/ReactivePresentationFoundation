// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks the registered-only default property-path type lookup.</summary>
[NotInParallel]
public sealed class PropertyPathRegisteredTypeNameTests
{
    /// <summary>The feature switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The sample indexer length.</summary>
    private const int SampleLength = 2;

    /// <summary>Generated names are available when the process starts in registered-only mode.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task GeneratedNamesAreAvailableAtRegisteredOnlyStartup()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(Environment.GetEnvironmentVariable("RPF_REQUIRE_REGISTERED_TYPE_NAMES")).IsNotEqualTo("1");
            return;
        }

        var found = RuntimeTypeRegistry.TryGetRegisteredType(typeof(TextBlock).Assembly, typeof(TextBlock).FullName!, out var registered);
        await Assert.That(found).IsTrue();
        await Assert.That(registered).IsEqualTo(typeof(TextBlock));
        var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "(TextBlock.Text)")!;
        await Assert.That(path.Path).IsEqualTo("(0)");
        await Assert.That(path.PathParameters[0]).IsEqualTo(TextBlock.TextProperty);
    }

    /// <summary>A retained framework name resolves without a context service.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredFrameworkOwnerResolvesWithoutContext()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RuntimeTypeRegistry.RegisterTypeName(typeof(TextBlock));
        RuntimeTypeRegistry.RegisterInitializer(typeof(TextBlock));
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "(TextBlock.Text)")!;
            await Assert.That(path.Path).IsEqualTo("(0)");
            await Assert.That(path.PathParameters[0]).IsEqualTo(TextBlock.TextProperty);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An unknown or differently cased name remains unresolved without context.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnregisteredAndWrongCaseNamesRemainUnresolved()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RuntimeTypeRegistry.RegisterTypeName(typeof(TextBlock));
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var converter = new PropertyPathConverter();
            var wrongCase = (PropertyPath)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "(textblock.Text)")!;
            var missing = (PropertyPath)converter.ConvertFrom(null, CultureInfo.InvariantCulture, "(MissingOwner.Value)")!;
            await Assert.That(wrongCase.Path).IsEqualTo("(textblock.Text)");
            await Assert.That(missing.Path).IsEqualTo("(MissingOwner.Value)");
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A registered name without required metadata reports the registration failure.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task NameWithoutRequiredMetadataReportsRegistrationFailure()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RuntimeTypeRegistry.RegisterTypeName(typeof(DependencyObjectType));
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(static () => new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "[(DependencyObjectType)sample]"))
                .Throws<RuntimeTypeRegistrationException>();
            await Assert.That(static () => new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "(DependencyObjectType.Name)"))
                .Throws<RuntimeTypeRegistrationException>();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Registered metadata permits a CLR value-type property to resolve.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredValueTypePropertyResolves()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RuntimeTypeRegistry.RegisterInitializer(typeof(Size));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Size));
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "(Size.Width)")!;
            await Assert.That(path.Path).IsEqualTo("(0)");
            await Assert.That(path.PathParameters[0]).IsEqualTo(typeof(Size).GetProperty(nameof(Size.Width)));
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A registered converter supports typed default-name indexers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredConverterResolvesTypedIndexer()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        RuntimeTypeRegistration<GridLength>.RegisterConverter();
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "[(GridLength)2]")!;
            await Assert.That(path.Path).IsEqualTo("[(0)]");
            await Assert.That(path.PathParameters[0]).IsEqualTo(new GridLength(SampleLength));
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }
}
