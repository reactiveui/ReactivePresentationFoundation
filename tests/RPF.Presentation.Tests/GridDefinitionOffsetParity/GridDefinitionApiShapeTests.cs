// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks the public shape of grid definition types against WPF.</summary>
public sealed class GridDefinitionApiShapeTests
{
    /// <summary>The shared size group used to verify round-tripping.</summary>
    private const string GroupName = "Group_1";

    /// <summary>The unsupported leading-digit group name.</summary>
    private const string LeadingDigitGroupName = "1Group";

    /// <summary>The unsupported group name containing a hyphen.</summary>
    private const string HyphenatedGroupName = "bad-name";

    /// <summary>The change notification hook that WPF's DefinitionBase does not override.</summary>
    private const string OnPropertyChangedName = "OnPropertyChanged";

    /// <summary>The assembly-qualified prefix of the WPF length converter name.</summary>
    private const string LengthConverterName = "System.Windows.LengthConverter, PresentationFramework";

    /// <summary>The BindingFlags used for public and protected instance members declared on one type.</summary>
    private const BindingFlags DeclaredInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>DefinitionBase exposes the WPF SharedSizeGroup dependency property and accessor.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedSizeGroupApiMatchesWpf()
    {
        var field = typeof(DefinitionBase).GetField(nameof(DefinitionBase.SharedSizeGroupProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var property = typeof(DefinitionBase).GetProperty(nameof(DefinitionBase.SharedSizeGroup), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        await Assert.That(field).IsNotNull();
        await Assert.That(field!.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(field.IsInitOnly).IsTrue();
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod!.IsPublic).IsTrue();
    }

    /// <summary>DefinitionBase carries the WPF localizability metadata that marks it as ignored.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefinitionBaseIsMarkedLocalizabilityIgnore()
    {
        var attribute = typeof(DefinitionBase).GetCustomAttribute<LocalizabilityAttribute>();

        await Assert.That(attribute).IsNotNull();
        await Assert.That(attribute!.Category).IsEqualTo(LocalizationCategory.Ignore);
    }

    /// <summary>The shared size group defaults to null, round-trips a valid name, and rejects invalid names.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SharedSizeGroupDefaultsToNullAndValidatesIdentifiers()
    {
        var column = new ColumnDefinition();
        var row = new RowDefinition();

        await Assert.That(column.SharedSizeGroup).IsNull();
        await Assert.That(row.SharedSizeGroup).IsNull();

        column.SharedSizeGroup = GroupName;
        row.SetValue(DefinitionBase.SharedSizeGroupProperty, GroupName);
        await Assert.That(column.SharedSizeGroup).IsEqualTo(GroupName);
        await Assert.That(row.SharedSizeGroup).IsEqualTo(GroupName);

        column.SharedSizeGroup = null;
        await Assert.That(column.SharedSizeGroup).IsNull();

        await Assert.That(() => column.SharedSizeGroup = string.Empty).Throws<ArgumentException>();
        await Assert.That(() => column.SharedSizeGroup = LeadingDigitGroupName).Throws<ArgumentException>();
        await Assert.That(() => row.SetValue(DefinitionBase.SharedSizeGroupProperty, HyphenatedGroupName)).Throws<ArgumentException>();
        await Assert.That(row.SharedSizeGroup).IsEqualTo(GroupName);
    }

    /// <summary>DefinitionBase does not add a public or protected invalidation override beyond WPF.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefinitionBaseDeclaresNoPropertyChangedOverride()
    {
        var overrideMethod = typeof(DefinitionBase).GetMethod(OnPropertyChangedName, DeclaredInstance);

        await Assert.That(overrideMethod).IsNull();
    }

    /// <summary>Length properties keep the WPF LengthConverter metadata on both the accessor and the dependency property field.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MinimumAndMaximumTrackLengthsCarryLengthConverter()
    {
        await AssertLengthConverter(typeof(ColumnDefinition), nameof(ColumnDefinition.MinWidth), nameof(ColumnDefinition.MinWidthProperty));
        await AssertLengthConverter(typeof(ColumnDefinition), nameof(ColumnDefinition.MaxWidth), nameof(ColumnDefinition.MaxWidthProperty));
        await AssertLengthConverter(typeof(RowDefinition), nameof(RowDefinition.MinHeight), nameof(RowDefinition.MinHeightProperty));
        await AssertLengthConverter(typeof(RowDefinition), nameof(RowDefinition.MaxHeight), nameof(RowDefinition.MaxHeightProperty));
    }

    /// <summary>Checks that a length accessor and its dependency property field expose the LengthConverter attribute.</summary>
    /// <param name="owner">The declaring type.</param>
    /// <param name="accessor">The property accessor name.</param>
    /// <param name="field">The dependency property field name.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertLengthConverter(Type owner, string accessor, string field)
    {
        var property = owner.GetProperty(accessor, BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var propertyConverter = property?.GetCustomAttribute<TypeConverterAttribute>();
        var fieldConverter = owner.GetField(field, BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly)?.GetCustomAttribute<TypeConverterAttribute>();

        await Assert.That(propertyConverter).IsNotNull();
        await Assert.That(propertyConverter!.ConverterTypeName).StartsWith(LengthConverterName);
        await Assert.That(fieldConverter).IsNotNull();
        await Assert.That(fieldConverter!.ConverterTypeName).StartsWith(LengthConverterName);
    }
}
