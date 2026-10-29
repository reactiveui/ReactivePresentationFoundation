// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks priority binding parent status against the WPF source lifecycle.</summary>
public sealed class PriorityBindingStatusParityTests
{
    /// <summary>The value supplied by the source.</summary>
    private const string SourceValue = "source";

    /// <summary>The value supplied when no child can produce a result.</summary>
    private const string FallbackValue = "fallback";

    /// <summary>The target value used in source-update tests.</summary>
    private const string EditedValue = "edited";

    /// <summary>A successful active child leaves the parent active until its binding is cleared.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SuccessfulParentBecomesActiveAndThenDetached()
    {
        var target = new TextBlock();
        var source = new Source();
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(Source.Value)) { Source = source });
        var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
        var initial = expression.Status;
        var child = expression.ActiveBindingExpression;
        var childStatus = child?.Status;
        var text = target.Text;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        var detached = expression.Status;

        await Assert.That(initial).IsEqualTo(BindingStatus.Active);
        await Assert.That(child).IsNotNull();
        await Assert.That(childStatus).IsEqualTo(BindingStatus.Active);
        await Assert.That(text).IsEqualTo(SourceValue);
        await Assert.That(detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>The parent is active before the first child reads its source during attachment.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentIsActiveDuringInitialChildSourceRead()
    {
        var target = new TextBlock();
        var observations = new List<BindingStatus?>();
        var source = new ObservingSource(() =>
            observations.Add(BindingOperations.GetPriorityBindingExpression(target, TextBlock.TextProperty)?.Status));
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(ObservingSource.Value)) { Source = source });
        var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
        var count = observations.Count;
        var first = count > 0 ? observations[0] : null;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        var detached = expression.Status;

        await Assert.That(count > 0).IsTrue();
        await Assert.That(first).IsEqualTo(BindingStatus.Active);
        await Assert.That(detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>An unavailable child uses the parent fallback, or reports an unavailable target without one.</summary>
    /// <param name="hasFallback">Whether the parent supplies a fallback value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MissingChildReportsParentFallbackStatus(bool hasFallback)
    {
        var target = new TextBlock();
        var binding = new PriorityBinding();
        if (hasFallback)
        {
            binding.FallbackValue = FallbackValue;
        }

        binding.Bindings.Add(new Binding("Missing") { Source = new Source() });
        var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
        var status = expression.Status;
        var child = expression.ActiveBindingExpression;
        var text = target.Text;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        var detached = expression.Status;

        await Assert.That(status).IsEqualTo(hasFallback ? BindingStatus.Active : BindingStatus.UpdateTargetError);
        await Assert.That(child).IsNull();
        await Assert.That(text).IsEqualTo(hasFallback ? FallbackValue : string.Empty);
        await Assert.That(detached).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>A later usable child does not reset the parent target error established by an absent fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParentTargetErrorRemainsAfterChildRecovers()
    {
        var source = new RecoveringSource();
        var binding = new PriorityBinding();
        binding.Bindings.Add(new Binding(nameof(RecoveringSource.Value)) { Source = source });
        var target = new TextBlock();
        var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, binding);
        var unavailable = expression.Status;
        source.Value = SourceValue;
        var recovered = expression.Status;
        var child = expression.ActiveBindingExpression;
        var text = target.Text;
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);

        await Assert.That(unavailable).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(recovered).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(child).IsNotNull();
        await Assert.That(text).IsEqualTo(SourceValue);
    }

    /// <summary>Explicit source updates are delegated to the active child and retain the parent's own status.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitChildSourceFailureDoesNotReplaceParentStatus()
    {
        var source = new Source();
        var converter = new ReverseConverter { Reject = true };
        var childDefinition = new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = converter,
        };
        var binding = new PriorityBinding();
        binding.Bindings.Add(childDefinition);
        var target = new TextBox();
        var expression = (PriorityBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        var initialParent = expression.Status;
        target.Text = EditedValue;
        expression.UpdateSource();
        var failedParent = expression.Status;
        var failedChild = expression.ActiveBindingExpression!.Status;
        var originalSource = source.Value;
        converter.Reject = false;
        expression.UpdateSource();
        var recoveredParent = expression.Status;
        var recoveredChild = expression.ActiveBindingExpression!.Status;
        var updatedSource = source.Value;
        BindingOperations.ClearBinding(target, TextBox.TextProperty);

        await Assert.That(initialParent).IsEqualTo(BindingStatus.Active);
        await Assert.That(failedParent).IsEqualTo(BindingStatus.Active);
        await Assert.That(failedChild).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(originalSource).IsEqualTo(SourceValue);
        await Assert.That(recoveredParent).IsEqualTo(BindingStatus.Active);
        await Assert.That(recoveredChild).IsEqualTo(BindingStatus.Active);
        await Assert.That(updatedSource).IsEqualTo(EditedValue);
    }

    /// <summary>Provides a readable and writable source.</summary>
    private sealed class Source
    {
        /// <summary>Gets or sets the source value.</summary>
        public string Value { get; set; } = SourceValue;
    }

    /// <summary>Observes the parent binding during a real source-property read.</summary>
    /// <param name="read">The callback invoked by the getter.</param>
    private sealed class ObservingSource(Action read)
    {
        /// <summary>Gets the source value after recording its binding state.</summary>
        public string Value
        {
            get
            {
                read();
                return SourceValue;
            }
        }
    }

    /// <summary>Notifies when a previously unavailable source produces a value.</summary>
    private sealed class RecoveringSource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the value observed by the binding.</summary>
        public object Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = DependencyProperty.UnsetValue;
    }

    /// <summary>Returns the unset sentinel until reverse conversion is allowed.</summary>
    private sealed class ReverseConverter : IValueConverter
    {
        /// <summary>Gets or sets whether reverse conversion is rejected.</summary>
        public bool Reject { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            Reject ? DependencyProperty.UnsetValue : value;
    }
}
