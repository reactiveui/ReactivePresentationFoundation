// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Exercises style application while observing canonical equality calls during sealing.</summary>
[NotInParallel]
public sealed class StyleApplicationIdentityTests
{
    /// <summary>The base style width or font size.</summary>
    private const double BaseValue = 42D;

    /// <summary>The derived style width or font size.</summary>
    private const double DerivedValue = 56D;

    /// <summary>The inherited height that remains after width is overridden.</summary>
    private const double BaseHeight = 10D;

    /// <summary>The height that activates property triggers.</summary>
    private const double TriggerHeight = 12D;

    /// <summary>The base style's active trigger width.</summary>
    private const double BaseTriggerWidth = 84D;

    /// <summary>The derived style's active trigger width.</summary>
    private const double DerivedTriggerWidth = 96D;

    /// <summary>The width assigned above all style layers.</summary>
    private const double LocalWidth = 99D;

    /// <summary>Explicit application composes inherited nodes after canonical loop checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitApplicationUsesReferenceIdentityAndActualInheritance()
    {
        var (inherited, style) = CreateElementStyles(typeof(Border));
        var element = new Border { Style = style };
        var inheritedHeight = element.Height;
        var derivedWidth = element.Width;
        element.Width = LocalWidth;
        var localWidth = element.Width;
        element.ClearValue(FrameworkElement.WidthProperty);
        var restoredWidth = element.Width;
        await Assert.That(inheritedHeight).IsEqualTo(BaseHeight);
        await Assert.That(derivedWidth).IsEqualTo(DerivedValue);
        await Assert.That(localWidth).IsEqualTo(LocalWidth);
        await Assert.That(restoredWidth).IsEqualTo(DerivedValue);
        await Assert.That(inherited.IsSealed && style.IsSealed && HasCanonicalSealingEqualityCalls(inherited, style)).IsTrue();
    }

    /// <summary>Implicit selection and resource refresh preserve inherited values without repeating loop checks.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ImplicitResourceRefreshKeepsDistinctStyleNodes()
    {
        var (inherited, style) = CreateElementStyles(typeof(Border));
        var element = new Border();
        element.Resources[typeof(Border)] = style;
        var initial = element.Width;
        element.Resources["identity-refresh"] = new();
        var refreshed = element.Width;
        var height = element.Height;
        element.Resources.Remove(typeof(Border));
        var retired = double.IsNaN(element.Width);
        await Assert.That(initial).IsEqualTo(DerivedValue);
        await Assert.That(refreshed).IsEqualTo(DerivedValue);
        await Assert.That(height).IsEqualTo(BaseHeight);
        await Assert.That(retired && HasCanonicalSealingEqualityCalls(inherited, style)).IsTrue();
    }

    /// <summary>Default/theme collection, trigger refresh, local masking and observation retirement retain actual precedence.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThemeAndStyleTriggerRefreshUseTheReusableIdentityPath()
    {
        var (inherited, style) = CreateElementStyles(typeof(Button));
        var inheritedTrigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = TriggerHeight };
        inheritedTrigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, BaseTriggerWidth));
        inherited.Triggers.Add(inheritedTrigger);
        var derivedTrigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = TriggerHeight };
        derivedTrigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, DerivedTriggerWidth));
        style.Triggers.Add(derivedTrigger);
        var element = new Button { Height = 0D };
        var themeForeground = element.Foreground;
        element.Style = style;
        var ordinary = element.Width;
        element.Height = TriggerHeight;
        var active = element.Width;
        element.Resources["identity-trigger-refresh"] = new();
        var refreshed = element.Width;
        element.Width = LocalWidth;
        var local = element.Width;
        element.ClearValue(FrameworkElement.WidthProperty);
        var unmasked = element.Width;
        element.Height = 0D;
        var inactive = element.Width;
        var themePreserved = ReferenceEquals(themeForeground, element.Foreground);
        element.Style = null;
        element.Height = TriggerHeight;
        var retired = double.IsNaN(element.Width);
        await Assert.That(ordinary).IsEqualTo(DerivedValue);
        await Assert.That(active).IsEqualTo(DerivedTriggerWidth);
        await Assert.That(refreshed).IsEqualTo(DerivedTriggerWidth);
        await Assert.That(local).IsEqualTo(LocalWidth);
        await Assert.That(unmasked).IsEqualTo(DerivedTriggerWidth);
        await Assert.That(inactive).IsEqualTo(DerivedValue);
        await Assert.That(themePreserved && retired && HasCanonicalSealingEqualityCalls(inherited, style)).IsTrue();
    }

    /// <summary>Framework content uses its independent explicit-style preflight and retains actual inherited formatting.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ContentApplicationComposesBaseAndDerivedValuesAndClearsThem()
    {
        var inherited = new ObservedStyle(typeof(Run));
        inherited.Setters.Add(new Setter(TextElement.FontSizeProperty, BaseValue));
        inherited.Setters.Add(new Setter(TextElement.ForegroundProperty, Brushes.Red));
        var style = new ObservedStyle(typeof(Run)) { BasedOn = inherited };
        style.Setters.Add(new Setter(TextElement.FontSizeProperty, DerivedValue));
        var element = new Run("identity");
        var originalFontSize = element.FontSize;
        var originalForeground = element.Foreground;
        element.Style = style;
        var fontSize = element.FontSize;
        var inheritedForeground = ReferenceEquals(element.Foreground, Brushes.Red);
        element.ClearValue(FrameworkContentElement.StyleProperty);
        var restored = Math.Abs(element.FontSize - originalFontSize) < double.Epsilon && ReferenceEquals(element.Foreground, originalForeground);
        await Assert.That(fontSize).IsEqualTo(DerivedValue);
        await Assert.That(inheritedForeground && restored && inherited.IsSealed && style.IsSealed && HasCanonicalSealingEqualityCalls(inherited, style)).IsTrue();
    }

    /// <summary>A genuine reference cycle remains invalid before any local style is replaced.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ActualCyclesStillRejectAndPreserveThePreviousAppliedStyle()
    {
        var previous = new Style(typeof(Border));
        previous.Setters.Add(new Setter(FrameworkElement.WidthProperty, BaseValue));
        var element = new Border { Style = previous };
        var (inherited, style) = CreateElementStyles(typeof(Border));
        inherited.BasedOn = style;
        Exception? failure = null;
        try
        {
            element.Style = style;
        }
        catch (Exception error)
        {
            failure = error;
        }

        var rejected = failure is InvalidOperationException && ReferenceEquals(element.Style, previous) &&
            !inherited.IsSealed && !style.IsSealed && style.Setters.IsSealed &&
            !inherited.Setters.IsSealed && style.Setters[0].IsSealed && !inherited.Setters[0].IsSealed;
        inherited.BasedOn = null;
        await Assert.That(rejected).IsTrue();
        await Assert.That(inherited.HashCalls + style.HashCalls).IsEqualTo(0);
        await Assert.That(inherited.DifferentStyleEqualityCalls).IsEqualTo(1);
        await Assert.That(style.DifferentStyleEqualityCalls).IsEqualTo(1);
        await Assert.That(element.Width).IsEqualTo(BaseValue);
    }

    /// <summary>An unrelated user hash failure must not become an application failure through the graph path.</summary>
    /// <param name="implicitStyle">Whether selection uses the reusable implicit-style path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ApplicationDoesNotInvokeAUserHashOverride(bool implicitStyle)
    {
        var style = new HashFailureStyle(typeof(Border));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, BaseValue));
        var element = new Border();
        if (implicitStyle)
        {
            element.Resources[typeof(Border)] = style;
        }
        else
        {
            element.Style = style;
        }

        await Assert.That(element.Width).IsEqualTo(BaseValue);
        await Assert.That(style.IsSealed).IsTrue();
    }

    /// <summary>Builds different nodes with both inherited and overridden public property values.</summary>
    /// <param name="type">The actual target type.</param>
    /// <returns>The actual base and derived style definitions.</returns>
    private static (ObservedStyle Inherited, ObservedStyle Style) CreateElementStyles(Type type)
    {
        var inherited = new ObservedStyle(type);
        inherited.Setters.Add(new Setter(FrameworkElement.WidthProperty, BaseValue));
        inherited.Setters.Add(new Setter(FrameworkElement.HeightProperty, BaseHeight));
        var style = new ObservedStyle(type) { BasedOn = inherited };
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, DerivedValue));
        return (inherited, style);
    }

    /// <summary>Checks the one derived-to-base equality comparison made by canonical loop detection.</summary>
    /// <param name="inherited">The base style.</param>
    /// <param name="style">The derived style.</param>
    /// <returns>Whether sealing alone performed the expected equality comparison without hashing.</returns>
    private static bool HasCanonicalSealingEqualityCalls(ObservedStyle inherited, ObservedStyle style) =>
        inherited.HashCalls == 0 && style.HashCalls == 0 && inherited.DifferentStyleEqualityCalls == 0 && style.DifferentStyleEqualityCalls == 1;

    /// <summary>Observes equality and colliding hashes while preserving reference comparisons.</summary>
    /// <param name="type">The target element or content type.</param>
    private sealed class ObservedStyle(Type type) : Style(type)
    {
        /// <summary>Gets observed virtual user hash calls.</summary>
        internal int HashCalls { get; private set; }

        /// <summary>Gets equality calls involving another style reference.</summary>
        internal int DifferentStyleEqualityCalls { get; private set; }

        /// <inheritdoc/>
        public override bool Equals(object? obj)
        {
            if (obj is Style && !ReferenceEquals(this, obj))
            {
                DifferentStyleEqualityCalls++;
            }

            return ReferenceEquals(this, obj);
        }

        /// <inheritdoc/>
        public override int GetHashCode() => RecordHashCall();

        /// <summary>Records hashing separately from the deliberately constant hash result.</summary>
        /// <returns>The deliberately colliding constant.</returns>
        private int RecordHashCall()
        {
            HashCalls++;
            return 0;
        }
    }

    /// <summary>Provides a legal user override whose failure must remain unrelated to graph traversal.</summary>
    /// <param name="type">The actual style target type.</param>
    private sealed class HashFailureStyle(Type type) : Style(type)
    {
        /// <inheritdoc/>
        public override int GetHashCode() => FailHash();

        /// <summary>Exposes an original user callback failure if hashing is unexpectedly requested.</summary>
        /// <returns>No value, because the user callback always throws.</returns>
        private static int FailHash() => throw new InvalidOperationException("User hashing is not style graph identity.");
    }
}
