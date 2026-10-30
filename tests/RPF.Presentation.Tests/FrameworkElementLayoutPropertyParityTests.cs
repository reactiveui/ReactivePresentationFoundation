// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks FrameworkElement layout and style identifiers against the WPF reference surface.</summary>
public sealed partial class FrameworkElementLayoutPropertyParityTests
{
    /// <summary>Declared static members on FrameworkElement, including non-public identifiers.</summary>
    private const BindingFlags DeclaredStatic = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.DeclaredOnly;

    /// <summary>Declared instance members on FrameworkElement, including non-public accessors.</summary>
    private const BindingFlags DeclaredInstance = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.DeclaredOnly;

    /// <summary>The metadata name of the protected internal theme key identifier.</summary>
    private const string DefaultStyleKeyName = "DefaultStyleKey";

    /// <summary>The theme key assigned through the protected accessor.</summary>
    private const string ThemeKey = "theme-key";

    /// <summary>The square available size used by layout probes.</summary>
    private const double AvailableDimension = 100D;

    /// <summary>The horizontal scale used by layout transform probes.</summary>
    private const double ScaleX = 2D;

    /// <summary>The vertical scale used by layout transform probes.</summary>
    private const double ScaleY = 3D;

    /// <summary>A value the read-only actual size identifiers must reject.</summary>
    private const double RejectedDimension = 5D;

    /// <summary>The layout identifiers and the flags WPF attaches to them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutIdentifiersCarryWpfMetadataFlags()
    {
        var useLayoutRounding = (FrameworkPropertyMetadata)FrameworkElement.UseLayoutRoundingProperty.GetMetadata(typeof(FrameworkElement));
        var layoutTransform = (FrameworkPropertyMetadata)FrameworkElement.LayoutTransformProperty.GetMetadata(typeof(FrameworkElement));
        var overridesDefaultStyle = (FrameworkPropertyMetadata)FrameworkElement.OverridesDefaultStyleProperty.GetMetadata(typeof(FrameworkElement));
        var defaultStyleKey = (FrameworkPropertyMetadata)StyleKeyProbe.Identifier.GetMetadata(typeof(FrameworkElement));

        await Assert.That(FrameworkElement.UseLayoutRoundingProperty.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That((bool)useLayoutRounding.DefaultValue!).IsFalse();
        await Assert.That(useLayoutRounding.Inherits).IsTrue();
        await Assert.That(useLayoutRounding.AffectsMeasure).IsTrue();

        await Assert.That(FrameworkElement.LayoutTransformProperty.PropertyType).IsEqualTo(typeof(Transform));
        await Assert.That(ReferenceEquals(layoutTransform.DefaultValue, Transform.Identity)).IsTrue();
        await Assert.That(layoutTransform.Inherits).IsFalse();
        await Assert.That(layoutTransform.AffectsMeasure).IsTrue();

        await Assert.That(FrameworkElement.OverridesDefaultStyleProperty.PropertyType).IsEqualTo(typeof(bool));
        await Assert.That((bool)overridesDefaultStyle.DefaultValue!).IsFalse();
        await Assert.That(overridesDefaultStyle.AffectsMeasure).IsTrue();

        await Assert.That(StyleKeyProbe.Identifier.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(defaultStyleKey.DefaultValue).IsNull();
        await Assert.That(defaultStyleKey.AffectsMeasure).IsTrue();
    }

    /// <summary>The actual size identifiers are read-only double properties with WPF's zero default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualSizeIdentifiersAreReadOnlyZeroDefaultDoubles()
    {
        await Assert.That(FrameworkElement.ActualWidthProperty.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(FrameworkElement.ActualHeightProperty.PropertyType).IsEqualTo(typeof(double));
        await Assert.That(FrameworkElement.ActualWidthProperty.ReadOnly).IsTrue();
        await Assert.That(FrameworkElement.ActualHeightProperty.ReadOnly).IsTrue();
        await Assert.That(FrameworkElement.ActualWidthProperty.GetMetadata(typeof(FrameworkElement)).DefaultValue).IsEqualTo(0D);
        await Assert.That(FrameworkElement.ActualHeightProperty.GetMetadata(typeof(FrameworkElement)).DefaultValue).IsEqualTo(0D);

        var widthMetadata = (FrameworkPropertyMetadata)FrameworkElement.ActualWidthProperty.GetMetadata(typeof(FrameworkElement));
        await Assert.That(widthMetadata.AffectsMeasure).IsFalse();
        await Assert.That(widthMetadata.AffectsArrange).IsFalse();
    }

    /// <summary>The authorization keys for the actual size identifiers are private, and public writes are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualSizeKeysAreNotPublicAndPublicWritesAreRejected()
    {
        var exposedKeys = 0;
        foreach (var field in typeof(FrameworkElement).GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
        {
            if (field.FieldType == typeof(DependencyPropertyKey) && !field.IsPrivate)
            {
                exposedKeys++;
            }
        }

        await Assert.That(exposedKeys).IsEqualTo(0);
        await Assert.That(typeof(FrameworkElement).GetNestedType("ActualSizeKeys", BindingFlags.NonPublic)?.IsNestedPrivate).IsTrue();

        var element = new FrameworkElement();
        await Assert.That(() => element.SetValue(FrameworkElement.ActualWidthProperty, RejectedDimension)).Throws<InvalidOperationException>();
        await Assert.That(() => element.ClearValue(FrameworkElement.ActualHeightProperty)).Throws<InvalidOperationException>();
    }

    /// <summary>DefaultStyleKey is a protected internal identifier with an object accessor that round-trips.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultStyleKeyIsProtectedInternalIdentifierWithObjectAccessor()
    {
        var field = typeof(FrameworkElement).GetField($"{DefaultStyleKeyName}Property", DeclaredStatic);
        var property = typeof(FrameworkElement).GetProperty(DefaultStyleKeyName, DeclaredInstance);

        await Assert.That(field?.IsFamilyOrAssembly).IsTrue();
        await Assert.That(field?.IsInitOnly).IsTrue();
        await Assert.That(property?.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(property?.GetMethod?.IsFamilyOrAssembly).IsTrue();
        await Assert.That(property?.SetMethod?.IsFamilyOrAssembly).IsTrue();

        var probe = new StyleKeyProbe();
        await Assert.That(probe.Key).IsNull();
        probe.Key = ThemeKey;
        await Assert.That(probe.Key).IsEqualTo(ThemeKey);
        await Assert.That(probe.GetValue(StyleKeyProbe.Identifier)).IsEqualTo(ThemeKey);
    }

    /// <summary>The public style and layout CLR properties route through their identifiers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutAndStylePropertiesRouteThroughIdentifiers()
    {
        var element = new FrameworkElement();
        await Assert.That(element.UseLayoutRounding).IsFalse();
        await Assert.That(element.OverridesDefaultStyle).IsFalse();
        await Assert.That(ReferenceEquals(element.LayoutTransform, Transform.Identity)).IsTrue();

        element.UseLayoutRounding = true;
        element.OverridesDefaultStyle = true;
        var transform = new ScaleTransform(ScaleX, ScaleY);
        element.LayoutTransform = transform;

        await Assert.That((bool)element.GetValue(FrameworkElement.UseLayoutRoundingProperty)!).IsTrue();
        await Assert.That((bool)element.GetValue(FrameworkElement.OverridesDefaultStyleProperty)!).IsTrue();
        await Assert.That(ReferenceEquals(element.GetValue(FrameworkElement.LayoutTransformProperty), transform)).IsTrue();
    }

    /// <summary>Layout rounding is inherited by descendants, while the layout transform is not.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UseLayoutRoundingInheritsWhileLayoutTransformStaysLocal()
    {
        var child = new FrameworkElement();
        var parent = new StackPanel { UseLayoutRounding = true, LayoutTransform = new ScaleTransform(ScaleX, ScaleX) };
        _ = parent.Children.Add(child);

        await Assert.That(child.UseLayoutRounding).IsTrue();
        await Assert.That(ReferenceEquals(child.LayoutTransform, Transform.Identity)).IsTrue();
    }

    /// <summary>Changing each layout-affecting identifier invalidates the element's measurement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LayoutAffectingIdentifiersInvalidateMeasure()
    {
        var available = new Size(AvailableDimension, AvailableDimension);

        var rounding = new FrameworkElement();
        rounding.Measure(available);
        await Assert.That(rounding.IsMeasureValid).IsTrue();
        rounding.UseLayoutRounding = true;
        await Assert.That(rounding.IsMeasureValid).IsFalse();

        var transform = new FrameworkElement();
        transform.Measure(available);
        transform.LayoutTransform = new ScaleTransform(ScaleX, ScaleX);
        await Assert.That(transform.IsMeasureValid).IsFalse();

        var overrides = new FrameworkElement();
        overrides.Measure(available);
        overrides.OverridesDefaultStyle = true;
        await Assert.That(overrides.IsMeasureValid).IsFalse();

        var key = new StyleKeyProbe();
        key.Measure(available);
        key.Key = ThemeKey;
        await Assert.That(key.IsMeasureValid).IsFalse();
    }

    /// <summary>Exposes DefaultStyleKey to the test assembly through a derived element, as WPF controls do.</summary>
    private sealed class StyleKeyProbe : FrameworkElement
    {
        /// <summary>Gets the theme style key identifier through the derived element.</summary>
        public static DependencyProperty Identifier => DefaultStyleKeyProperty;

        /// <summary>Gets or sets the theme style key through the protected accessor.</summary>
        public object? Key
        {
            get => DefaultStyleKey;
            set => DefaultStyleKey = value!;
        }
    }
}
