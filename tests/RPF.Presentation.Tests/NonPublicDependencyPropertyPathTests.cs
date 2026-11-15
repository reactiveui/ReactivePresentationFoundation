// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Verifies a binding path given by name finds a dependency property whose field is not public, as in WPF.</summary>
public sealed class NonPublicDependencyPropertyPathTests
{
    /// <summary>The first value of the source.</summary>
    private const string First = "first";

    /// <summary>The second value of the source.</summary>
    private const string Second = "second";

    /// <summary>The name of the dependency property.</summary>
    private const string SecretName = "Secret";

    /// <summary>A value set on an element source.</summary>
    private const string Changed = "changed";

    /// <summary>Verifies the binding reads the property and follows its changes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathByNameFindsAPrivateDependencyProperty()
    {
        var source = new Source();
        source.SetSecret(First);
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(SecretName) { Source = source });
        var initial = target.Text;
        source.SetSecret(Second);

        await Assert.That(initial).IsEqualTo(First);
        await Assert.That(target.Text).IsEqualTo(Second);
    }

    /// <summary>Verifies a property that a base type registered privately is found from a derived source.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathByNameFindsThePropertyOfABaseType()
    {
        var source = new DerivedSource();
        source.SetSecret(First);
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(SecretName) { Source = source });

        await Assert.That(target.Text).IsEqualTo(First);
    }

    /// <summary>Verifies a two-way binding writes the property back, for a source that is not an element and for one that is.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PathByNameWritesAPrivateDependencyPropertyBack()
    {
        var source = new Source();
        var element = new ElementSource();
        var first = new TextBox();
        var second = new TextBox();
        _ = first.SetBinding(TextBox.TextProperty, new Binding(SecretName) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        _ = second.SetBinding(TextBox.TextProperty, new Binding(SecretName) { Source = element, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });

        first.Text = First;
        second.Text = Second;
        element.SetSecret(Changed);

        await Assert.That(source.GetSecret()).IsEqualTo(First);
        await Assert.That(element.GetSecret()).IsEqualTo(Changed);
        await Assert.That(second.Text).IsEqualTo(Changed);
    }

    /// <summary>Verifies a path whose middle segment is such a property is followed and observed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MiddleSegmentMayBeAPrivateDependencyProperty()
    {
        var inner = new Source();
        inner.SetSecret(First);
        var holder = new Holder();
        holder.SetInner(inner);
        var target = new TextBox();
        _ = target.SetBinding(TextBox.TextProperty, new Binding("Inner.Secret") { Source = holder, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
        var initial = target.Text;
        var replacement = new Source();
        replacement.SetSecret(Second);
        holder.SetInner(replacement);
        var replaced = target.Text;
        target.Text = "written";

        await Assert.That(initial).IsEqualTo(First);
        await Assert.That(replaced).IsEqualTo(Second);
        await Assert.That(replacement.GetSecret()).IsEqualTo("written");
        await Assert.That(inner.GetSecret()).IsEqualTo(First);
    }

    /// <summary>A source whose dependency property has no public field and no property accessor.</summary>
    private class Source : DependencyObject
    {
        /// <summary>Identifies the secret value.</summary>
        private static readonly DependencyProperty SecretProperty = DependencyProperty.Register(SecretName, typeof(string), typeof(Source));

        /// <summary>Sets the secret value.</summary>
        /// <param name="value">The value.</param>
        internal void SetSecret(string value) => SetValue(SecretProperty, value);

        /// <summary>Gets the secret value.</summary>
        /// <returns>The value.</returns>
        internal string? GetSecret() => (string?)GetValue(SecretProperty);
    }

    /// <summary>An element whose dependency property has no public field and no property accessor.</summary>
    private sealed class ElementSource : FrameworkElement
    {
        /// <summary>Identifies the secret value.</summary>
        private static readonly DependencyProperty SecretProperty = DependencyProperty.Register(SecretName, typeof(string), typeof(ElementSource));

        /// <summary>Sets the secret value.</summary>
        /// <param name="value">The value.</param>
        internal void SetSecret(string value) => SetValue(SecretProperty, value);

        /// <summary>Gets the secret value.</summary>
        /// <returns>The value.</returns>
        internal string? GetSecret() => (string?)GetValue(SecretProperty);
    }

    /// <summary>A holder whose private dependency property holds a source.</summary>
    private sealed class Holder : DependencyObject
    {
        /// <summary>Identifies the inner source.</summary>
        private static readonly DependencyProperty InnerProperty = DependencyProperty.Register("Inner", typeof(Source), typeof(Holder));

        /// <summary>Sets the inner source.</summary>
        /// <param name="value">The source.</param>
        internal void SetInner(Source value) => SetValue(InnerProperty, value);
    }

    /// <summary>A source derived from the one that registers the property.</summary>
    private sealed class DerivedSource : Source;
}
