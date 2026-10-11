// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using System.Xaml;
using WpfXamlReader = System.Windows.Markup.XamlReader;

namespace RPF.Presentation.Tests;

/// <summary>Checks the WPF UIElement Uid dependency property and XAML directive alias.</summary>
public sealed class UIElementIsVisibleParityUidTests
{
    /// <summary>The localization identifier used by property and XAML tests.</summary>
    private const string Identifier = "screen.border";

    /// <summary>The public API uses WPF's declared member, oblivious nullability, and metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UidApiAndMetadataMatchWpf()
    {
        var type = typeof(UIElement);
        var field = type.GetField(nameof(UIElement.UidProperty), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var property = type.GetProperty(nameof(UIElement.Uid), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var dp = UIElement.UidProperty;
        var metadata = dp.GetMetadata(type);
        var nullability = new NullabilityInfoContext();
        var fieldState = nullability.Create(field!).ReadState;
        var propertyState = nullability.Create(property!);

        await Assert.That(field).IsNotNull();
        await Assert.That(field!.IsInitOnly).IsTrue();
        await Assert.That(field.FieldType).IsEqualTo(typeof(DependencyProperty));
        await Assert.That(fieldState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(property.GetMethod!.IsPublic).IsTrue();
        await Assert.That(property.SetMethod!.IsPublic).IsTrue();
        await Assert.That(propertyState.ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(propertyState.WriteState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(dp.Name).IsEqualTo(nameof(UIElement.Uid));
        await Assert.That(dp.OwnerType).IsEqualTo(type);
        await Assert.That(dp.PropertyType).IsEqualTo(typeof(string));
        await Assert.That(dp.ReadOnly).IsFalse();
        await Assert.That(metadata.GetType()).IsEqualTo(typeof(UIPropertyMetadata));
        await Assert.That(metadata.DefaultValue).IsEqualTo(string.Empty);
        await Assert.That(metadata.PropertyChangedCallback).IsNull();
        await Assert.That(metadata.CoerceValueCallback).IsNull();
    }

    /// <summary>CLR and dependency-property assignments retain null, reject wrong types and clear to the default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UidAssignmentsAndClearPreserveLocalValues()
    {
        var element = new UIElement();
        var initial = element.Uid;
        var initialLocal = element.ReadLocalValue(UIElement.UidProperty);
        element.Uid = Identifier;
        var assigned = element.Uid;
        var assignedLocal = element.ReadLocalValue(UIElement.UidProperty);
        element.Uid = null!;
        var nullValue = element.Uid;
        var nullLocal = element.ReadLocalValue(UIElement.UidProperty);
        var invalid = CaptureFailure(() => element.SetValue(UIElement.UidProperty, new()));
        var afterInvalid = element.Uid;
        var localAfterInvalid = element.ReadLocalValue(UIElement.UidProperty);
        element.SetValue(UIElement.UidProperty, Identifier);
        var directValue = element.Uid;
        element.ClearValue(UIElement.UidProperty);
        var cleared = element.Uid;
        var clearedLocal = element.ReadLocalValue(UIElement.UidProperty);

        await Assert.That(initial).IsEqualTo(string.Empty);
        await Assert.That(initialLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(assigned).IsEqualTo(Identifier);
        await Assert.That(assignedLocal).IsEqualTo(Identifier);
        await Assert.That(nullValue).IsNull();
        await Assert.That(nullLocal).IsNull();
        await Assert.That(invalid).IsTypeOf<ArgumentException>();
        await Assert.That(afterInvalid).IsNull();
        await Assert.That(localAfterInvalid).IsNull();
        await Assert.That(directValue).IsEqualTo(Identifier);
        await Assert.That(cleared).IsEqualTo(string.Empty);
        await Assert.That(clearedLocal).IsSameReferenceAs(DependencyProperty.UnsetValue);
    }

    /// <summary>The inherited Uid attribute supplies the alias used by x:Uid on a derived control.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedBorderInheritsUidAliasAndPublicReaderAssignsIt()
    {
        const string Markup = "<Border xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' "
            + "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' x:Uid='screen.border'/>";
        var direct = typeof(UIElement).GetCustomAttribute<UidPropertyAttribute>(false);
        var inherited = typeof(Border).GetCustomAttribute<UidPropertyAttribute>(true);
        var schema = new XamlSchemaContext();
        var alias = schema.GetXamlType(typeof(Border)).GetAliasedProperty(XamlLanguage.Uid);
        var parsed = (Border)WpfXamlReader.Parse(Markup);
        var parsedUid = parsed.Uid;
        var parsedLocal = parsed.ReadLocalValue(UIElement.UidProperty);

        await Assert.That(direct).IsNotNull();
        await Assert.That(direct!.Name).IsEqualTo(nameof(UIElement.Uid));
        await Assert.That(inherited).IsNotNull();
        await Assert.That(inherited!.Name).IsEqualTo(nameof(UIElement.Uid));
        await Assert.That(alias).IsNotNull();
        await Assert.That(alias!.Name).IsEqualTo(nameof(UIElement.Uid));
        await Assert.That(parsedUid).IsEqualTo(Identifier);
        await Assert.That(parsedLocal).IsEqualTo(Identifier);
    }

    /// <summary>Captures a synchronous property assignment failure without yielding the owner thread.</summary>
    /// <param name="action">The property operation.</param>
    /// <returns>The exception, or null when the operation succeeded.</returns>
    private static Exception? CaptureFailure(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
