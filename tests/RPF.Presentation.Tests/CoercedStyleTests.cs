// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies a type can replace the style of its elements through a coerce callback of the style property, as in WPF.</summary>
public sealed class CoercedStyleTests
{
    /// <summary>The tag the coerced style gives the element.</summary>
    private const string Coerced = "coerced";

    /// <summary>The tag a style set on the element gives it.</summary>
    private const string Local = "local";

    /// <summary>The number of style changes after the style was applied and removed.</summary>
    private const int TwoChanges = 2;

    /// <summary>Verifies the coerced style is applied when the element is coerced, and removed when the type supplies none.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CoercedStyleIsApplied()
    {
        var element = new CoercingElement();
        var before = (element.Style, element.Tag);
        var beforeValue = element.GetValue(FrameworkElement.StyleProperty);
        var style = CreateStyle(Coerced);
        element.Supplied = style;
        element.CoerceValue(FrameworkElement.StyleProperty);
        var applied = (element.Style, element.Tag);
        var appliedValue = element.GetValue(FrameworkElement.StyleProperty);
        var appliedChanges = element.StyleChanges;
        element.Supplied = null;
        element.CoerceValue(FrameworkElement.StyleProperty);
        var removed = (element.Style, element.Tag);
        var removedValue = element.GetValue(FrameworkElement.StyleProperty);

        await Assert.That(before.Style).IsNull();
        await Assert.That(before.Tag).IsNull();
        await Assert.That(applied.Style).IsSameReferenceAs(style);
        await Assert.That(applied.Tag).IsEqualTo(Coerced);
        await Assert.That(removed.Style).IsNull();
        await Assert.That(removed.Tag).IsNull();
        await Assert.That(beforeValue).IsNull();
        await Assert.That(appliedValue).IsSameReferenceAs(style);
        await Assert.That(appliedChanges).IsEqualTo(1);
        await Assert.That(removedValue).IsNull();
        await Assert.That(element.StyleChanges).IsEqualTo(TwoChanges);
    }

    /// <summary>Verifies the callback receives the style set on the element and may keep it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CallbackSeesTheStyleSetOnTheElement()
    {
        var local = CreateStyle(Local);
        var element = new CoercingElement { Style = local };
        var kept = (ReferenceEquals(element.Style, local), Equals(element.Tag, Local), ReferenceEquals(element.LastBase, local));
        var supplied = CreateStyle(Coerced);
        element.Supplied = supplied;
        element.CoerceValue(FrameworkElement.StyleProperty);

        await Assert.That(kept).IsEqualTo((true, true, true));
        await Assert.That(element.Style).IsSameReferenceAs(supplied);
        await Assert.That(element.Tag).IsEqualTo(Coerced);
    }

    /// <summary>Creates a style that sets the tag of an element.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>The style.</returns>
    private static Style CreateStyle(string tag)
    {
        var style = new Style(typeof(CoercingElement));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, tag));
        return style;
    }

    /// <summary>An element whose type replaces its style by the one it is supplied with.</summary>
    private sealed class CoercingElement : Border
    {
        /// <summary>Initializes static members of the <see cref="CoercingElement"/> class.</summary>
        static CoercingElement() => StyleProperty.OverrideMetadata(typeof(CoercingElement), new FrameworkPropertyMetadata(null, null, CoerceStyle));

        /// <summary>Gets or sets the style the type supplies; null to keep the style the element has.</summary>
        internal Style? Supplied { get; set; }

        /// <summary>Gets how often the style property changed.</summary>
        internal int StyleChanges { get; private set; }

        /// <summary>Gets the style the callback was last asked to coerce.</summary>
        internal object? LastBase { get; private set; }

        /// <inheritdoc/>
        protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
        {
            base.OnPropertyChanged(e);
            StyleChanges += e.Property == StyleProperty ? 1 : 0;
        }

        /// <summary>Replaces the style of an element by the supplied one.</summary>
        /// <param name="d">The element.</param>
        /// <param name="baseValue">The style found for the element.</param>
        /// <returns>The style to use.</returns>
        private static object? CoerceStyle(DependencyObject d, object? baseValue)
        {
            var element = (CoercingElement)d;
            element.LastBase = baseValue;
            return element.Supplied ?? baseValue;
        }
    }
}
