// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies binding direction and explicit source updates.</summary>
public sealed class TwoWayBindingTests
{
    /// <summary>The test text.</summary>
    private const string TargetText = "target";

    /// <summary>The test text.</summary>
    private const string CurrentText = "current";

    /// <summary>The test text.</summary>
    private const string EditedText = "edited";

    /// <summary>The test text.</summary>
    private const string InitialText = "initial";

    /// <summary>Verifies default text edits commit on lost focus and preserve the expression.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task TextEditsCommitOnLostFocus()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBox();
        var other = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = source });
        _ = target.Focus();
        target.SetCurrentValue(TextBox.TextProperty, EditedText);
        var before = source.Text;
        _ = other.Focus();
        var after = source.Text;
        source.Text = "later";
        var refreshed = target.Text;
        expression.Dispose();
        await Assert.That(before).IsEqualTo(InitialText);
        await Assert.That(after).IsEqualTo(EditedText);
        await Assert.That(refreshed).IsEqualTo("later");
    }

    /// <summary>Verifies explicit updates and converter direction.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ExplicitSourceUpdateWaitsForRequest()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(TextBlock.Text))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit
        });
        target.SetCurrentValue(TextBox.TextProperty, EditedText);
        var before = source.Text;
        expression.UpdateSource();
        var after = source.Text;
        expression.Dispose();
        await Assert.That(before).IsEqualTo(InitialText);
        await Assert.That(after).IsEqualTo(EditedText);
    }

    /// <summary>Verifies nested paths replace subscriptions when an intermediate object changes.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task NestedPathsObserveReplacementAndDetachOldLeaf()
    {
        var first = new TextBlock { Text = "first" };
        var second = new TextBlock { Text = "second" };
        var model = new NestedModel { Child = first };
        var target = new TextBlock();
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding("Child.Text") { Source = model });
        model.Child = second;
        first.Text = "stale";
        var replaced = target.Text;
        second.Text = CurrentText;
        var current = target.Text;
        expression.Dispose();
        second.Text = "detached";
        var detached = target.Text;
        await Assert.That(replaced).IsEqualTo("second");
        await Assert.That(current).IsEqualTo(CurrentText);
        await Assert.That(detached).IsEqualTo(CurrentText);
    }

    /// <summary>Verifies source-only bindings activate with the metadata default and write edits.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task SourceOnlyBindingUsesDefaultAndWritesEdits()
    {
        var source = new TextBlock { Text = "source" };
        var target = new TextBox { Text = TargetText };
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(TextBlock.Text))
        {
            Source = source,
            Mode = BindingMode.OneWayToSource,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        });
        var initial = source.Text;
        source.Text = "source edit";
        var preserved = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, "target edit");
        var edited = source.Text;
        expression.Dispose();
        await Assert.That(initial).IsEqualTo(string.Empty);
        await Assert.That(preserved).IsEqualTo(string.Empty);
        await Assert.That(edited).IsEqualTo("target edit");
    }

    /// <summary>Verifies converter direction, sentinels, and one-time refresh behavior.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task ConverterTransfersInBothDirections()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, new Binding(nameof(TextBlock.Text))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            Converter = new TextConverter()
        });
        var converted = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, "[edited]");
        var convertedBack = source.Text;
        target.SetCurrentValue(TextBox.TextProperty, "ignore");
        var ignored = source.Text;
        expression.Dispose();
        await Assert.That(converted).IsEqualTo("[initial]");
        await Assert.That(convertedBack).IsEqualTo(EditedText);
        await Assert.That(ignored).IsEqualTo(EditedText);
    }

    /// <summary>Verifies one-time bindings transfer only on context replacement.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task OneTimeBindingIgnoresChangesUntilContextReplacement()
    {
        var first = new TextBlock { Text = InitialText };
        var second = new TextBlock { Text = CurrentText };
        var target = new TextBlock { DataContext = first };
        var expression = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Mode = BindingMode.OneTime });
        first.Text = EditedText;
        ((BindingExpression)expression).Refresh();
        var unchanged = target.Text;
        target.DataContext = second;
        var replaced = target.Text;
        expression.Dispose();
        await Assert.That(unchanged).IsEqualTo(InitialText);
        await Assert.That(replaced).IsEqualTo(CurrentText);
    }

    /// <summary>Verifies an unavailable nested source preserves the target and resumes after replacement.</summary>
    /// <returns>The test task.</returns>
    [Test]
    public async Task UnavailableNestedSourcePreservesTarget()
    {
        var source = new NestedModel();
        var target = new TextBox { Text = InitialText };
        var expression = target.SetBinding(TextBox.TextProperty, new Binding("Child.Text")
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
        });
        var initial = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, EditedText);
        source.Child = new TextBlock { Text = CurrentText };
        var replaced = target.Text;
        expression.Dispose();
        ((BindingExpression)expression).Refresh();
        await Assert.That(() => expression.UpdateSource()).Throws<InvalidOperationException>();
        await Assert.That(() => expression.UpdateTarget()).Throws<InvalidOperationException>();
        await Assert.That(initial).IsEqualTo(string.Empty);
        await Assert.That(replaced).IsEqualTo(CurrentText);
    }

    /// <summary>Converts a text value with explicit delimiters.</summary>
    private sealed class TextConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => $"[{value}]";

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) =>
            value is string text && text.StartsWith('[') && text.EndsWith(']') ? text[1..^1] : Binding.DoNothing;
    }

    /// <summary>Provides an observable intermediate property.</summary>
    private sealed class NestedModel : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the nested source.</summary>
        public TextBlock? Child
        {
            get => field;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Child)));
            }
        }
    }
}
