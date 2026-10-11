// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Markup;
using System.Windows.Navigation;

namespace RPF.Presentation.Tests;

/// <summary>Checks the service context supplied to default binding converters.</summary>
[NotInParallel]
public sealed class BindingDefaultConverterContextTests
{
    /// <summary>Expected calls for two conversions.</summary>
    private const int TwoConversions = 2;

    /// <summary>Expected calls for three conversions.</summary>
    private const int ThreeConversions = 3;

    /// <summary>Snapshots taken by converter calls.</summary>
    private static readonly List<Snapshot> Snapshots = [];

    /// <summary>An optional conversion invoked within another converter call.</summary>
    private static Action? _nestedConversion;

    /// <summary>The target converter receives a reusable context with the target's base URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TargetConverterReceivesAndReusesContext()
    {
        Snapshots.Clear();
        var uri = new Uri("https://example.test/target/", UriKind.Absolute);
        var source = new TargetSource();
        var target = new Target();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(TargetSource.Value)) { Source = source });
        source.Change();

        await Assert.That(Snapshots.Count).IsEqualTo(TwoConversions);
        await VerifySnapshot(Snapshots[0], uri);
        await VerifySnapshot(Snapshots[1], uri);
        await Assert.That(Snapshots[0].Context).IsSameReferenceAs(Snapshots[1].Context);
    }

    /// <summary>The source converter receives the same context contract as the target converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SourceConverterReceivesContext()
    {
        Snapshots.Clear();
        var uri = new Uri("https://example.test/source/", UriKind.Absolute);
        var target = new SourceTarget();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(SourceTarget.ValueProperty, new Binding(nameof(SourceSource.Value)) { Source = new SourceSource() });

        await Assert.That(Snapshots.Count).IsEqualTo(1);
        await VerifySnapshot(Snapshots[0], uri);
    }

    /// <summary>The object-source conversion path supplies the target's context too.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ObjectSourceConverterReceivesContext()
    {
        Snapshots.Clear();
        var uri = new Uri("https://example.test/object/", UriKind.Absolute);
        var target = new Target();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(ObjectSource.Value)) { Source = new ObjectSource() });

        await Assert.That(Snapshots.Count).IsEqualTo(1);
        await VerifySnapshot(Snapshots[0], uri);
    }

    /// <summary>Nested conversions use a separate context without changing the outer target URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedConversionPreservesOuterContext()
    {
        Snapshots.Clear();
        var outerUri = new Uri("https://example.test/outer/", UriKind.Absolute);
        var innerUri = new Uri("https://example.test/inner/", UriKind.Absolute);
        var outer = new Target();
        var inner = new Target();
        outer.SetValue(BaseUriHelper.BaseUriProperty, outerUri);
        inner.SetValue(BaseUriHelper.BaseUriProperty, innerUri);
        BindingExpressionBase? innerExpression = null;
        SetNestedConversion(() => innerExpression = inner.SetBinding(Target.ValueProperty, new Binding(nameof(TargetSource.Value)) { Source = new TargetSource() }));
        try
        {
            using var outerExpression = outer.SetBinding(Target.ValueProperty, new Binding(nameof(TargetSource.Value)) { Source = new TargetSource() });
            await Assert.That(Snapshots.Count).IsEqualTo(TwoConversions);
            await VerifySnapshot(Snapshots[0], outerUri);
            await VerifySnapshot(Snapshots[1], innerUri);
            await Assert.That(Snapshots[0].Context).IsNotSameReferenceAs(Snapshots[1].Context);
            await Assert.That(Snapshots[0].UriAfterNested).IsEqualTo(outerUri);
        }
        finally
        {
            SetNestedConversion(null);
            innerExpression?.Dispose();
        }
    }

    /// <summary>The URI is cached for one conversion and refreshed for the next.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BaseUriIsCachedOnlyDuringCurrentConversion()
    {
        Snapshots.Clear();
        var originalUri = new Uri("https://example.test/original/", UriKind.Absolute);
        var changedUri = new Uri("https://example.test/changed/", UriKind.Absolute);
        var source = new TargetSource();
        var target = new Target();
        target.SetValue(BaseUriHelper.BaseUriProperty, originalUri);
        SetNestedConversion(() => target.SetValue(BaseUriHelper.BaseUriProperty, changedUri));
        try
        {
            using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(TargetSource.Value)) { Source = source });
            source.Change();

            await Assert.That(Snapshots.Count).IsEqualTo(TwoConversions);
            await VerifySnapshot(Snapshots[0], originalUri);
            await Assert.That(Snapshots[0].UriAfterNested).IsEqualTo(originalUri);
            await VerifySnapshot(Snapshots[1], changedUri);
            await Assert.That(Snapshots[0].Context).IsSameReferenceAs(Snapshots[1].Context);
        }
        finally
        {
            SetNestedConversion(null);
        }
    }

    /// <summary>The reverse conversion receives the same reusable context and target URI.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWaySourceConverterReceivesContextInBothDirections()
    {
        Snapshots.Clear();
        var uri = new Uri("https://example.test/reverse/", UriKind.Absolute);
        var source = new SourceSource();
        var target = new SourceTarget();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(SourceTarget.ValueProperty, new Binding(nameof(SourceSource.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        target.SetCurrentValue(SourceTarget.ValueProperty, new ConvertedOutput());
        expression.UpdateSource();

        await Assert.That(Snapshots.Count).IsGreaterThanOrEqualTo(TwoConversions);
        await VerifySnapshot(Snapshots[0], uri);
        await VerifySnapshot(Snapshots[1], uri);
        await Assert.That(Snapshots[0].Context).IsSameReferenceAs(Snapshots[1].Context);
        await Assert.That(source.Writes).IsEqualTo(1);
    }

    /// <summary>A converter exception releases its context for a subsequent conversion.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterFailureReleasesContextForReuse()
    {
        Snapshots.Clear();
        var uri = new Uri("https://example.test/failure/", UriKind.Absolute);
        var source = new TargetSource();
        var target = new Target();
        target.SetValue(BaseUriHelper.BaseUriProperty, uri);
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(nameof(TargetSource.Value)) { Source = source });
        TargetConverter.FailNextConversion();
        source.Change();
        source.Change();

        await Assert.That(Snapshots.Count).IsEqualTo(ThreeConversions);
        await VerifySnapshot(Snapshots[1], uri);
        await VerifySnapshot(Snapshots[2], uri);
        await Assert.That(Snapshots[0].Context).IsSameReferenceAs(Snapshots[1].Context);
        await Assert.That(Snapshots[1].Context).IsSameReferenceAs(Snapshots[2].Context);
        await Assert.That(target.Value).IsNotNull();
    }

    /// <summary>Verifies the context's observable service and descriptor contracts.</summary>
    /// <param name="snapshot">The state recorded during conversion.</param>
    /// <param name="uri">The expected target URI.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task VerifySnapshot(Snapshot snapshot, Uri uri)
    {
        await Assert.That(snapshot.Context).IsNotNull();
        await Assert.That(snapshot.UriService).IsSameReferenceAs(snapshot.Context);
        await Assert.That(snapshot.BaseUri).IsEqualTo(uri);
        await Assert.That(snapshot.Instance).IsNull();
        await Assert.That(snapshot.Container).IsNull();
        await Assert.That(snapshot.PropertyDescriptor).IsNull();
        await Assert.That(snapshot.ComponentChanging).IsFalse();
        await Assert.That(snapshot.SetterRejected).IsTrue();
        await Assert.That(snapshot.OtherService).IsNull();
    }

    /// <summary>Captures service state while the context still owns its target.</summary>
    /// <param name="context">The converter context.</param>
    private static void Capture(ITypeDescriptorContext? context)
    {
        var uriContext = context?.GetService(typeof(IUriContext)) as IUriContext;
        var snapshot = CreateSnapshot(context, uriContext);
        context?.OnComponentChanged();
        Snapshots.Add(snapshot);
        var nested = _nestedConversion;
        _nestedConversion = null;
        nested?.Invoke();
        snapshot.UriAfterNested = uriContext?.BaseUri;
    }

    /// <summary>Captures the descriptor state and the URI service's setter behavior.</summary>
    /// <param name="context">The converter context.</param>
    /// <param name="uriContext">The URI service.</param>
    /// <returns>The captured state.</returns>
    private static Snapshot CreateSnapshot(ITypeDescriptorContext? context, IUriContext? uriContext)
    {
        return new Snapshot
        {
            Context = context,
            UriService = uriContext,
            BaseUri = uriContext?.BaseUri,
            Instance = context?.Instance,
            Container = context?.Container,
            PropertyDescriptor = context?.PropertyDescriptor,
            ComponentChanging = context?.OnComponentChanging() ?? true,
            OtherService = context?.GetService(typeof(IDisposable)),
            SetterRejected = IsUriSetterRejected(uriContext),
        };
    }

    /// <summary>Checks whether setting a base URI is rejected.</summary>
    /// <param name="uriContext">The URI service.</param>
    /// <returns>Whether the setter throws the expected exception.</returns>
    private static bool IsUriSetterRejected(IUriContext? uriContext)
    {
        if (uriContext is null)
        {
            return false;
        }

        try
        {
            uriContext.BaseUri = new("https://example.test/rejected/", UriKind.Absolute);
            return false;
        }
        catch (NotSupportedException)
        {
            return true;
        }
    }

    /// <summary>Sets or clears the nested conversion callback.</summary>
    /// <param name="conversion">The callback, if any.</param>
    private static void SetNestedConversion(Action? conversion) => _nestedConversion = conversion;

    /// <summary>A source value converted by the target converter.</summary>
    public sealed class Input
    {
        /// <summary>Gets a marker for the input.</summary>
        public string Text => "input";
    }

    /// <summary>A value whose converter handles the input.</summary>
    [TypeConverter(typeof(TargetConverter))]
    public sealed class Output
    {
        /// <summary>Gets a marker for the result.</summary>
        public string Text => "output";
    }

    /// <summary>Captures the context used for target conversion.</summary>
    public sealed class TargetConverter : TypeConverter
    {
        /// <summary>Whether the next conversion should fail after capturing its context.</summary>
        private static bool _failNext;

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(Input);

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            Capture(context);
            ThrowIfRequested();
            return new Output();
        }

        /// <summary>Requests one conversion failure.</summary>
        internal static void FailNextConversion() => _failNext = true;

        /// <summary>Throws for a requested failure and clears the request.</summary>
        private static void ThrowIfRequested()
        {
            if (!_failNext)
            {
                return;
            }

            _failNext = false;
            throw new InvalidOperationException("requested converter failure");
        }
    }

    /// <summary>A source value whose converter handles the output.</summary>
    [TypeConverter(typeof(SourceConverter))]
    public sealed class ConvertibleInput
    {
        /// <summary>Gets a marker for the input.</summary>
        public string Text => "source";
    }

    /// <summary>The result of source conversion.</summary>
    public sealed class ConvertedOutput
    {
        /// <summary>Gets a marker for the result.</summary>
        public string Text => "target";
    }

    /// <summary>Captures the context used for source conversion.</summary>
    public sealed class SourceConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(ConvertedOutput);

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(ConvertedOutput);

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            Capture(context);
            return new ConvertedOutput();
        }

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            Capture(context);
            return new ConvertibleInput();
        }
    }

    /// <summary>A notifying source for the target converter.</summary>
    private sealed class TargetSource : INotifyPropertyChanged
    {
        /// <inheritdoc />
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the value to convert.</summary>
        public Input Value => new();

        /// <summary>Notifies the binding of a new value.</summary>
        public void Change() => PropertyChanged?.Invoke(this, new(nameof(Value)));
    }

    /// <summary>An object-typed source for the object converter strategy.</summary>
    private sealed class ObjectSource
    {
        /// <summary>Gets the value to convert.</summary>
        public object Value => new Input();
    }

    /// <summary>A source that counts reverse conversion writes.</summary>
    private sealed class SourceSource
    {
        /// <summary>Gets or sets the source value.</summary>
        public ConvertibleInput Value
        {
            get;
            set
            {
                field = value;
                Writes++;
            }
        } = new();

        /// <summary>Gets the number of source writes.</summary>
        public int Writes { get; private set; }
    }

    /// <summary>A target for conversion using the target value's converter.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the target value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(Output), typeof(Target));

        /// <summary>Gets the converted value.</summary>
        public Output? Value => (Output?)GetValue(ValueProperty);
    }

    /// <summary>A target for conversion using the source value's converter.</summary>
    private sealed class SourceTarget : FrameworkElement
    {
        /// <summary>Identifies the target value.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(ConvertedOutput), typeof(SourceTarget));

        /// <summary>Gets the converted value.</summary>
        public ConvertedOutput? Value => (ConvertedOutput?)GetValue(ValueProperty);
    }

    /// <summary>Records observable context state while a converter runs.</summary>
    private sealed class Snapshot
    {
        /// <summary>Gets the descriptor context.</summary>
        public ITypeDescriptorContext? Context { get; init; }

        /// <summary>Gets the URI service.</summary>
        public object? UriService { get; init; }

        /// <summary>Gets the target's base URI.</summary>
        public Uri? BaseUri { get; init; }

        /// <summary>Gets the descriptor instance.</summary>
        public object? Instance { get; init; }

        /// <summary>Gets the descriptor container.</summary>
        public IContainer? Container { get; init; }

        /// <summary>Gets the property descriptor.</summary>
        public PropertyDescriptor? PropertyDescriptor { get; init; }

        /// <summary>Gets whether component changes are permitted.</summary>
        public bool ComponentChanging { get; init; }

        /// <summary>Gets or sets whether the URI setter rejected a change.</summary>
        public bool SetterRejected { get; set; }

        /// <summary>Gets an unrelated service lookup result.</summary>
        public object? OtherService { get; init; }

        /// <summary>Gets or sets the URI after a nested conversion.</summary>
        public Uri? UriAfterNested { get; set; }
    }
}
