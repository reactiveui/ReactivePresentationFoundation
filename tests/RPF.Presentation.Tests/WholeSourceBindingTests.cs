// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies bindings that select the complete source object.</summary>
public sealed class WholeSourceBindingTests
{
    /// <summary>Verifies empty and dot paths transfer replacement inherited contexts.</summary>
    /// <param name="path">The whole-source path.</param>
    /// <param name="mode">The transfer mode.</param>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    [Arguments("", BindingMode.OneWay)]
    [Arguments(".", BindingMode.OneWay)]
    [Arguments("", BindingMode.OneTime)]
    [Arguments(".", BindingMode.OneTime)]
    public async Task WholeSourceTracksInheritedContextReplacement(string path, BindingMode mode)
    {
        var first = new object();
        var second = new object();
        var parent = new StackPanel { DataContext = first };
        var target = new ContentControl();
        _ = parent.Children.Add(target);
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(path) { Mode = mode });
        var initial = target.Content;
        parent.DataContext = second;
        var replacement = target.Content;
        expression.Dispose();
        parent.DataContext = new();
        var detached = target.Content;
        await Assert.That(initial).IsSameReferenceAs(first);
        await Assert.That(replacement).IsSameReferenceAs(second);
        await Assert.That(detached).IsSameReferenceAs(second);
    }

    /// <summary>Verifies a default binding resolves contexts assigned after attachment.</summary>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    public async Task DefaultBindingResolvesLateContext()
    {
        var source = new object();
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding());
        var initial = target.Content;
        target.DataContext = source;
        var resolved = target.Content;
        expression.Dispose();
        await Assert.That(initial).IsNull();
        await Assert.That(resolved).IsSameReferenceAs(source);
    }

    /// <summary>Verifies an explicit whole source takes precedence over the context.</summary>
    /// <param name="path">The whole-source path.</param>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task WholeSourceUsesExplicitSource(string path)
    {
        var source = new object();
        var target = new ContentControl { DataContext = new() };
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding(path) { Source = source });
        var initial = target.Content;
        target.DataContext = new();
        var replacement = target.Content;
        expression.Dispose();
        await Assert.That(initial).IsSameReferenceAs(source);
        await Assert.That(replacement).IsSameReferenceAs(source);
    }

    /// <summary>Verifies converters receive the whole object after context replacement.</summary>
    /// <param name="path">The whole-source path.</param>
    /// <returns>The asynchronous test task.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task WholeSourceConverterReceivesReplacementObject(string path)
    {
        var target = new TextBlock { DataContext = new TextBlock { Text = "first" } };
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(path) { Converter = new WholeSourceConverter() });
        var initial = target.Text;
        target.DataContext = new TextBlock { Text = "second" };
        var replacement = target.Text;
        expression.Dispose();
        await Assert.That(initial).IsEqualTo("first");
        await Assert.That(replacement).IsEqualTo("second");
    }

    /// <summary>Extracts text from the complete source element.</summary>
    private sealed class WholeSourceConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            value is TextBlock source ? source.Text : Binding.DoNothing;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => Binding.DoNothing;
    }
}
