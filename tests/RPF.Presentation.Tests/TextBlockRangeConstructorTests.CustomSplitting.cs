// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies runtime shell construction and local property retention during range editing.</summary>
public sealed partial class TextBlockRangeConstructorTests
{
    /// <summary>The native custom Run local value.</summary>
    private const int CustomRunValue = 99;

    /// <summary>The native custom Span local value.</summary>
    private const int CustomSpanValue = 88;

    /// <summary>The native custom Run font size.</summary>
    private const double RunFontSize = 24;

    /// <summary>The native custom Span font size.</summary>
    private const double SpanFontSize = 30;

    /// <summary>Copies writable local properties to each split runtime shell.</summary>
    /// <param name="kind">The custom shell selector.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("span")]
    [Arguments("run")]
    [Arguments("link")]
    public async Task RangeConstructorsCopyCustomLocalProperties(string kind)
    {
        PropertyRun run = new() { Text = "abcd", Name = "run", Value = CustomRunValue, FontSize = RunFontSize };
        Span owner = kind == "link" ? new MergeableLink { NavigateUri = new("https://example.test"), TargetName = "target" } : new PropertySpan { Value = CustomSpanValue };
        owner.Name = "owner";
        owner.FontSize = SpanFontSize;
        if (kind != "run")
        {
            owner.Inlines.Add(run);
        }

        Paragraph paragraph = new(kind == "run" ? run : owner);
        paragraph.Inlines.Add(new Run("tail"));
        FlowDocument document = new(paragraph);
        var wrapper = new Bold(run.ContentStart.GetPositionAtOffset(1)!, paragraph.ContentEnd);
        var clonedRun = kind == "run" ? (PropertyRun)wrapper.Inlines[0] : (PropertyRun)((Span)wrapper.Inlines[0]).Inlines[0];
        await Assert.That(clonedRun.Name).IsEqualTo("run");
        await Assert.That(clonedRun.Value).IsEqualTo(CustomRunValue);
        await Assert.That(clonedRun.FontSize).IsEqualTo(RunFontSize);
        if (kind != "run")
        {
            var clone = (Span)wrapper.Inlines[0];
            await Assert.That(clone.Name).IsEqualTo("owner");
            await Assert.That(clone.FontSize).IsEqualTo(SpanFontSize);
            await AssertCustomShellProperties(owner, clone);
        }

        await VerifyOwnership(document);
    }

    /// <summary>Retains native constructor failures after text normalization has split the original Run.</summary>
    /// <param name="kind">The constructor failure selector.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("private")]
    [Arguments("missing")]
    [Arguments("throwing")]
    public async Task RangeConstructorsRetainCustomShellConstructorFailures(string kind)
    {
        Run run = new("abcd");
        Span owner = kind switch
        {
            "private" => new PrivateConstructorSpan(true),
            "missing" => new MissingConstructorSpan(1),
            _ => new ThrowingConstructorSpan(true),
        };
        owner.Inlines.Add(run);
        Paragraph paragraph = new(new Run("before"));
        paragraph.Inlines.Add(owner);
        paragraph.Inlines.Add(new Run("after"));
        FlowDocument document = new(paragraph);
        var failure = await Assert.That(() => new Bold(run.ContentStart, run.ContentStart.GetPositionAtOffset(MiddleOffset)!)).Throws<Exception>();
        await Assert.That(failure!.GetType()).IsEqualTo(kind == "throwing" ? typeof(TargetInvocationException) : typeof(MissingMethodException));
        if (kind == "throwing")
        {
            await Assert.That(failure.InnerException!.GetType()).IsEqualTo(typeof(InvalidOperationException));
            await Assert.That(failure.InnerException.Message).IsEqualTo("clone-failure");
        }
        else
        {
            var expected = kind == "private"
                ? $"No parameterless constructor defined for type '{owner.GetType().FullName}'."
                : $"Cannot dynamically create an instance of type '{owner.GetType().FullName}'. Reason: No parameterless constructor defined.";
            await Assert.That(failure.Message).IsEqualTo(expected);
        }

        await Assert.That(Tree(document)).IsEqualTo($"D[P[R(before),{owner.GetType().Name}[R(ab),R(cd)],R(after)]]");
        await VerifyOwnership(document);
    }

    /// <summary>Flattens bindings while retaining object identities and constructor-owned readonly values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RangeConstructorsCopyResolvedLocalValuesWithoutCloningReferences()
    {
        PropertySource source = new() { Value = CustomRunValue };
        object reference = new();
        SolidColorBrush brush = new(Colors.Red);
        PropertyRun run = new() { Text = "abcd", Reference = reference, Background = brush };
        run.SetReadOnly(MiddleOffset);
        _ = BindingOperations.SetBinding(run, PropertyRun.ValueProperty, new Binding(nameof(PropertySource.Value)) { Source = source });
        Paragraph paragraph = new(run);
        _ = new FlowDocument(paragraph);
        var wrapper = new Bold(run.ContentStart.GetPositionAtOffset(1)!, run.ContentEnd.GetPositionAtOffset(-1)!);
        source.Value = CustomSpanValue;
        await Assert.That(run.Value).IsEqualTo(CustomSpanValue);
        var clone = (PropertyRun)wrapper.Inlines[0];
        await Assert.That(clone.Value).IsEqualTo(CustomRunValue);
        await Assert.That(BindingOperations.GetBindingExpression(clone, PropertyRun.ValueProperty)).IsNull();
        await Assert.That(clone.ReadLocalValue(PropertyRun.ValueProperty).GetType()).IsEqualTo(typeof(int));
        await Assert.That(clone.Reference).IsSameReferenceAs(reference);
        await Assert.That(clone.Background).IsSameReferenceAs(brush);
        await Assert.That(run.ReadOnly).IsEqualTo(MiddleOffset);
        await Assert.That(clone.ReadOnly).IsEqualTo(1);
    }

    /// <summary>Checks navigation and custom local values on a split shell.</summary>
    /// <param name="source">The retained source.</param>
    /// <param name="clone">The split shell.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task AssertCustomShellProperties(Span source, Span clone)
    {
        if (source is PropertySpan)
        {
            await Assert.That(((PropertySpan)clone).Value).IsEqualTo(CustomSpanValue);
        }
        else
        {
            await Assert.That(((Hyperlink)clone).NavigateUri).IsEqualTo(((Hyperlink)source).NavigateUri);
            await Assert.That(((Hyperlink)clone).TargetName).IsEqualTo("target");
        }
    }

    /// <summary>Declares an additional writable local property.</summary>
    private sealed class PropertySpan : Span
    {
        /// <summary>Identifies the custom local value.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(PropertySpan), new(-1));

        /// <summary>Gets or sets the custom local value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    }

    /// <summary>Declares a text shell with an additional writable local property.</summary>
    private sealed class PropertyRun : Run
    {
        /// <summary>Identifies the custom local value.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(int), typeof(PropertyRun), new(-1));

        /// <summary>Identifies an arbitrary reference value.</summary>
        public static readonly DependencyProperty ReferenceProperty = DependencyProperty.Register(nameof(Reference), typeof(object), typeof(PropertyRun));

        /// <summary>Identifies the constructor-owned local value.</summary>
        private static readonly DependencyPropertyKey ReadOnlyKey = DependencyProperty.RegisterReadOnly(nameof(ReadOnly), typeof(int), typeof(PropertyRun), new(0));

        /// <summary>Initializes a new instance of the <see cref="PropertyRun"/> class.</summary>
        public PropertyRun() => SetReadOnly(1);

        /// <summary>Gets or sets the custom local value.</summary>
        public int Value { get => (int)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets the arbitrary reference value.</summary>
        public object? Reference { get => GetValue(ReferenceProperty); set => SetValue(ReferenceProperty, value); }

        /// <summary>Gets the constructor-owned local value.</summary>
        public int ReadOnly => (int)GetValue(ReadOnlyKey.DependencyProperty);

        /// <summary>Changes the constructor-owned local value.</summary>
        /// <param name="value">The new value.</param>
        public void SetReadOnly(int value) => SetValue(ReadOnlyKey, value);
    }

    /// <summary>Supplies a changing value for native binding-flattening behavior.</summary>
    private sealed class PropertySource : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the source value.</summary>
        public int Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }
    }

    /// <summary>Offers only a private parameterless constructor for cloning.</summary>
    private sealed class PrivateConstructorSpan : Span
    {
        /// <summary>Initializes a new instance of the <see cref="PrivateConstructorSpan"/> class.</summary>
        /// <param name="initialize">Whether initial construction is allowed.</param>
        public PrivateConstructorSpan(bool initialize) => ArgumentOutOfRangeException.ThrowIfEqual(initialize, false);

        /// <summary>Initializes a new instance of the <see cref="PrivateConstructorSpan"/> class.</summary>
        private PrivateConstructorSpan()
        {
        }
    }

    /// <summary>Omits a parameterless constructor.</summary>
    /// <param name="marker">The initial construction marker.</param>
    private sealed class MissingConstructorSpan(int marker) : Span
    {
        /// <summary>Gets the initial construction marker.</summary>
        public int Marker { get; } = marker;
    }

    /// <summary>Fails only when its public parameterless cloning constructor runs.</summary>
    private sealed class ThrowingConstructorSpan : Span
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingConstructorSpan"/> class.</summary>
        public ThrowingConstructorSpan() => throw new InvalidOperationException("clone-failure");

        /// <summary>Initializes a new instance of the <see cref="ThrowingConstructorSpan"/> class.</summary>
        /// <param name="initialize">Whether initial construction is allowed.</param>
        public ThrowingConstructorSpan(bool initialize) => ArgumentOutOfRangeException.ThrowIfEqual(initialize, false);
    }
}
