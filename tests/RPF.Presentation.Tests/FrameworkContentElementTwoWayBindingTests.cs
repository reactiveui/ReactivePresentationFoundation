// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Shares source-writing content binding regressions with native WPF.</summary>
[NotInParallel]
public sealed class FrameworkContentElementTwoWayBindingTests
{
    /// <summary>The initial observed source value.</summary>
    private const string InitialValue = "first";

    /// <summary>The target proposal that writes immediately.</summary>
    private const string TargetValue = "target";

    /// <summary>The proposal waiting for a source-update trigger.</summary>
    private const string PendingValue = "pending";

    /// <summary>The replacement binding's source value.</summary>
    private const string ReplacementValue = "replacement";

    /// <summary>The proposal supplied during reentrant replacement.</summary>
    private const string ProposedValue = "proposed";

    /// <summary>Supplies a target whose metadata selects source writes.</summary>
    private static readonly DependencyProperty TwoWayProperty = DependencyProperty.RegisterAttached(
        "ContentTwoWayParity",
        typeof(object),
        typeof(FrameworkContentElementTwoWayBindingTests),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    /// <summary>Default metadata and explicit TwoWay retain the expression on target assignment.</summary>
    /// <param name="target">The target property cohort.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("tag")]
    [Arguments("metadata")]
    [Arguments("text")]
    public async Task PropertyChangedRetainsExpression(string target)
    {
        var source = new Source();
        var run = new Run { DataContext = source };
        var property = SelectProperty(target);
        var expression = run.SetBinding(property, new Binding(nameof(Source.Name))
        {
            Mode = target == "tag" ? BindingMode.TwoWay : BindingMode.Default,
        });
        var initial = run.GetValue(property);
        run.SetValue(property, TargetValue);
        var written = source.Name;
        var retained = run.GetBindingExpression(property);
        var raw = run.ReadLocalValue(property);
        var dirty = expression.IsDirty;
        source.Name = "source";
        var forwarded = run.GetValue(property);
        await Assert.That(initial).IsEqualTo(InitialValue);
        await Assert.That(written).IsEqualTo(TargetValue);
        await Assert.That(retained).IsSameReferenceAs(expression);
        await Assert.That(raw).IsSameReferenceAs(expression);
        await Assert.That(dirty).IsFalse();
        await Assert.That(forwarded).IsEqualTo("source");
    }

    /// <summary>Explicit updates keep the proposal until the caller requests a source write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitRetainsPendingTarget()
    {
        var source = new Source();
        var run = new Run();
        var expression = (BindingExpression)run.SetBinding(
            FrameworkContentElement.TagProperty,
            new Binding(nameof(Source.Name)) { Source = source, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit });
        run.Tag = PendingValue;
        var before = source.Name;
        var dirty = expression.IsDirty;
        var target = run.Tag;
        expression.UpdateSource();
        var after = source.Name;
        var clean = !expression.IsDirty;
        await Assert.That(before).IsEqualTo(InitialValue);
        await Assert.That(dirty).IsTrue();
        await Assert.That(target).IsEqualTo(PendingValue);
        await Assert.That(after).IsEqualTo(PendingValue);
        await Assert.That(clean).IsTrue();
    }

    /// <summary>Logical lost focus flushes a deferred proposal on nonvisual content.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LostFocusWritesPendingTarget()
    {
        var source = new Source();
        var run = new Run { DataContext = source };
        var expression = (BindingExpression)run.SetBinding(
            FrameworkContentElement.TagProperty,
            new Binding(nameof(Source.Name)) { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.LostFocus });
        run.Tag = PendingValue;
        var before = source.Name;
        var dirty = expression.IsDirty;
        run.RaiseEvent(new(ContentElement.LostFocusEvent));
        var after = source.Name;
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        await Assert.That(before).IsEqualTo(InitialValue);
        await Assert.That(dirty).IsTrue();
        await Assert.That(after).IsEqualTo(PendingValue);
        await Assert.That(retained).IsSameReferenceAs(expression);
    }

    /// <summary>Context replacement retires the old source and redirects subsequent target writes.</summary>
    /// <param name="inherited">Whether the source context belongs to a containing span.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContextReplacementRedirectsWrites(bool inherited)
    {
        var first = new Source();
        var second = new Source { Name = "second" };
        var span = new Span { DataContext = first };
        var run = new Run();
        if (inherited)
        {
            span.Inlines.Add(run);
        }
        else
        {
            run.DataContext = first;
        }

        var expression = run.SetBinding(TwoWayProperty, new Binding(nameof(Source.Name)));
        if (inherited)
        {
            span.DataContext = second;
        }
        else
        {
            run.DataContext = second;
        }

        var replaced = run.GetValue(TwoWayProperty);
        first.Name = "obsolete";
        run.SetValue(TwoWayProperty, TargetValue);
        var written = second.Name;
        var old = first.Name;
        var retained = run.GetBindingExpression(TwoWayProperty);
        await Assert.That(replaced).IsEqualTo("second");
        await Assert.That(written).IsEqualTo(TargetValue);
        await Assert.That(old).IsEqualTo("obsolete");
        await Assert.That(retained).IsSameReferenceAs(expression);
    }

    /// <summary>Empty source-write paths fail before replacing an installed expression.</summary>
    /// <param name="path">The absent or empty path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(null)]
    [Arguments("")]
    public async Task EmptyPathPreservesInstalledBinding(string? path)
    {
        var source = new Source();
        var run = new Run { DataContext = source };
        var original = run.SetBinding(FrameworkContentElement.TagProperty, nameof(Source.Name));
        var binding = path is null ? new Binding() : new Binding(path);
        binding.Mode = BindingMode.TwoWay;
        var failure = Capture(() => run.SetBinding(FrameworkContentElement.TagProperty, binding));
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        var value = run.Tag;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained).IsSameReferenceAs(original);
        await Assert.That(value).IsEqualTo(InitialValue);
    }

    /// <summary>Read-only source failure retains the newly attached identity without calling its getter.</summary>
    /// <param name="path">The source property without a public setter.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(nameof(Source.ReadOnly))]
    [Arguments(nameof(Source.PrivateSet))]
    public async Task ReadOnlySourceFailureRetainsNewExpression(string path)
    {
        var source = new Source();
        source.SetPrivateValue("private");
        var run = new Run { DataContext = source };
        var original = run.SetBinding(FrameworkContentElement.TagProperty, nameof(Source.Name));
        var requested = new Binding(path) { Mode = BindingMode.TwoWay };
        var failure = Capture(() => run.SetBinding(FrameworkContentElement.TagProperty, requested));
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        var raw = run.ReadLocalValue(FrameworkContentElement.TagProperty);
        var gets = source.ReadOnlyGets;
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(retained).IsNotNull();
        await Assert.That(retained).IsNotSameReferenceAs(original);
        await Assert.That(retained?.ParentBinding).IsSameReferenceAs(requested);
        await Assert.That(raw).IsSameReferenceAs(retained);
        await Assert.That(gets).IsEqualTo(0);
    }

    /// <summary>A rejected source setter publishes validation while preserving the proposal and binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceSetterFailurePreservesBinding()
    {
        var source = new Source { RejectWrites = true };
        var run = new Run();
        var expression = (BindingExpression)run.SetBinding(
            FrameworkContentElement.TagProperty,
            new Binding(nameof(Source.Name)) { Source = source, Mode = BindingMode.TwoWay, ValidatesOnExceptions = true });
        var failure = Capture(() => run.Tag = "rejected");
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        var value = run.Tag;
        var unchanged = source.Name;
        var error = expression.HasValidationError;
        await Assert.That(failure).IsNull();
        await Assert.That(retained).IsSameReferenceAs(expression);
        await Assert.That(value).IsEqualTo("rejected");
        await Assert.That(unchanged).IsEqualTo(InitialValue);
        await Assert.That(error).IsTrue();
    }

    /// <summary>A source setter's accepted normalization returns to the target.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceSetterNormalizationRetransfers()
    {
        var source = new Source { NormalizeWrites = true };
        var run = new Run();
        var expression = run.SetBinding(
            FrameworkContentElement.TagProperty,
            new Binding(nameof(Source.Name)) { Source = source, Mode = BindingMode.TwoWay });
        run.Tag = "accepted";
        var sourceValue = source.Name;
        var targetValue = run.Tag;
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty);
        await Assert.That(sourceValue).IsEqualTo("ACCEPTED");
        await Assert.That(targetValue).IsEqualTo("ACCEPTED");
        await Assert.That(retained).IsSameReferenceAs(expression);
    }

    /// <summary>Replacing the expression during ConvertBack prevents the retired source write.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterReplacementRetainsNewBinding()
    {
        var source = new Source();
        var replacement = new Source { Name = ReplacementValue };
        var run = new Run();
        var next = new Binding(nameof(Source.Name)) { Source = replacement };
        var converter = new ReplacingConverter { BeforeConvertBack = () => run.SetBinding(FrameworkContentElement.TagProperty, next) };
        _ = run.SetBinding(
            FrameworkContentElement.TagProperty,
            new Binding(nameof(Source.Name)) { Source = source, Mode = BindingMode.TwoWay, Converter = converter });
        run.Tag = ProposedValue;
        var sourceValue = source.Name;
        var targetValue = run.Tag;
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty)?.ParentBinding;
        await Assert.That(sourceValue).IsEqualTo(InitialValue);
        await Assert.That(targetValue).IsEqualTo(ReplacementValue);
        await Assert.That(retained).IsSameReferenceAs(next);
    }

    /// <summary>Replacement during an actual source write owns the final target publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetterReplacementRetainsNewBinding()
    {
        var source = new Source();
        var replacement = new Source { Name = ReplacementValue };
        var run = new Run();
        var next = new Binding(nameof(Source.Name)) { Source = replacement };
        source.AfterWrite = () => run.SetBinding(FrameworkContentElement.TagProperty, next);
        _ = run.SetBinding(
            FrameworkContentElement.TagProperty,
            new Binding(nameof(Source.Name)) { Source = source, Mode = BindingMode.TwoWay });
        run.Tag = ProposedValue;
        var sourceValue = source.Name;
        var targetValue = run.Tag;
        var retained = run.GetBindingExpression(FrameworkContentElement.TagProperty)?.ParentBinding;
        await Assert.That(sourceValue).IsEqualTo(ProposedValue);
        await Assert.That(targetValue).IsEqualTo(ReplacementValue);
        await Assert.That(retained).IsSameReferenceAs(next);
    }

    /// <summary>Selects a target with native default binding metadata.</summary>
    /// <param name="target">The target cohort.</param>
    /// <returns>The property identity.</returns>
    private static DependencyProperty SelectProperty(string target) => target switch
    {
        "metadata" => TwoWayProperty,
        "text" => Run.TextProperty,
        _ => FrameworkContentElement.TagProperty,
    };

    /// <summary>Captures a dispatcher-affine operation before asynchronous assertions.</summary>
    /// <param name="action">The operation under inspection.</param>
    /// <returns>The thrown failure, or null.</returns>
    private static Exception? Capture(Action action)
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

    /// <summary>Provides source notification, setter failure and reentry callbacks.</summary>
    public sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets whether the setter rejects its input.</summary>
        public bool RejectWrites { get; set; }

        /// <summary>Gets or sets whether the setter normalizes accepted text.</summary>
        public bool NormalizeWrites { get; set; }

        /// <summary>Gets or sets the callback invoked after a source write.</summary>
        public Action? AfterWrite { get; set; }

        /// <summary>Gets the number of read-only getter invocations.</summary>
        public int ReadOnlyGets { get; private set; }

        /// <summary>Gets a property whose getter must never run during writable-path validation.</summary>
        public string ReadOnly
        {
            get
            {
                ReadOnlyGets++;
                return "read-only";
            }
        }

        /// <summary>Gets a property whose private setter does not admit binding writes.</summary>
        public string PrivateSet { get; private set; } = "private";

        /// <summary>Gets or sets the live text value.</summary>
        public string? Name
        {
            get;
            set
            {
                if (RejectWrites)
                {
                    throw new InvalidOperationException("The source rejected its value.");
                }

                field = NormalizeWrites ? value?.ToUpperInvariant() : value;
                AfterWrite?.Invoke();
                PropertyChanged?.Invoke(this, new(nameof(Name)));
            }
        } = InitialValue;

        /// <summary>Writes the inaccessible binding property through source-owned code.</summary>
        /// <param name="value">The private property's next value.</param>
        public void SetPrivateValue(string value) => PrivateSet = value;
    }

    /// <summary>Exposes a callback-capable back conversion with an identity forward conversion.</summary>
    private sealed class ReplacingConverter : IValueConverter
    {
        /// <summary>Gets or sets the callback invoked before returning the proposal.</summary>
        public Action? BeforeConvertBack { get; set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            BeforeConvertBack?.Invoke();
            return value;
        }
    }
}
