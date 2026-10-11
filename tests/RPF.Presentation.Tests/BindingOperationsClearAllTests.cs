// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks whole-target binding retirement and callback snapshot semantics.</summary>
[NotInParallel]
public sealed class BindingOperationsClearAllTests
{
    /// <summary>The initial source value.</summary>
    private const string InitialText = "clear-all-initial";

    /// <summary>The later source value.</summary>
    private const string LaterText = "clear-all-later";

    /// <summary>The ordinary value assigned during a clear callback.</summary>
    private const string LiteralText = "clear-all-literal";

    /// <summary>The key identifying an unrelated dynamic resource.</summary>
    private const string ResourceKey = "clear-all-resource";

    /// <summary>Checks the canonical public method signature and oblivious target metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicSignatureMatchesCanonicalMethod()
    {
        var method = typeof(BindingOperations).GetMethod(nameof(BindingOperations.ClearAllBindings))!;
        var parameters = method.GetParameters();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(void));
        await Assert.That(parameters.Length).IsEqualTo(1);
        await Assert.That(parameters[0].ParameterType).IsEqualTo(typeof(DependencyObject));
        await Assert.That(parameters[0].Name).IsEqualTo("target");
        await Assert.That(new NullabilityInfoContext().Create(parameters[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
    }

    /// <summary>Rejects a null target using the canonical argument name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullTargetUsesCanonicalGuard()
    {
        string? parameter = null;
        try
        {
            BindingOperations.ClearAllBindings(null!);
        }
        catch (ArgumentNullException exception)
        {
            parameter = exception.ParamName;
        }

        await Assert.That(parameter).IsEqualTo("target");
    }

    /// <summary>Retires ordinary, aggregate and priority expressions together and releases their sources.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearsSingleMultiAndPriorityBindingsTogether()
    {
        var target = new FrameworkElement();
        var properties = new[] { CreateProperty(), CreateProperty(), CreateProperty() };
        var sources = new[] { new Source(), new Source(), new Source() };
        var multi = new MultiBinding { Converter = new FirstValueConverter() };
        multi.Bindings.Add(Define(sources[1]));
        var priority = new PriorityBinding();
        priority.Bindings.Add(Define(sources[2]));
        _ = BindingOperations.SetBinding(target, properties[0], Define(sources[0]));
        _ = BindingOperations.SetBinding(target, properties[1], multi);
        _ = BindingOperations.SetBinding(target, properties[2], priority);
        foreach (var property in properties)
        {
            await Assert.That(target.GetValue(property)).IsEqualTo(InitialText);
        }

        BindingOperations.ClearAllBindings(target);
        for (var index = 0; index < properties.Length; index++)
        {
            sources[index].Value = LaterText;
            await Assert.That(target.GetValue(properties[index])).IsNull();
            await Assert.That(BindingOperations.GetBindingExpressionBase(target, properties[index])).IsNull();
            await Assert.That(target.ReadLocalValue(properties[index])).IsSameReferenceAs(DependencyProperty.UnsetValue);
            await Assert.That(sources[index].Subscribers).IsEqualTo(0);
        }
    }

    /// <summary>Includes missing-path bindings and local bindings that have never published a target value.</summary>
    /// <param name="unpublished">Whether the initial transfer declines publication with DoNothing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearsUnavailableBindings(bool unpublished)
    {
        var target = new FrameworkElement();
        var property = CreateProperty();
        var definition = unpublished ? new Binding { Source = Binding.DoNothing } : new Binding("Missing") { Source = new() };
        var expression = BindingOperations.SetBinding(target, property, definition);
        await Assert.That(BindingOperations.GetBinding(target, property)).IsSameReferenceAs(definition);
        await Assert.That(target.ReadLocalValue(property)).IsSameReferenceAs(expression);

        BindingOperations.ClearAllBindings(target);

        await Assert.That(BindingOperations.GetBindingExpressionBase(target, property)).IsNull();
        await Assert.That(target.GetValue(property)).IsNull();
    }

    /// <summary>Preserves plain values, dynamic resources, template expressions and named CLR bindings.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PreservesValuesOutsideLocalDependencyPropertyBindings()
    {
        var target = new ClrTarget();
        var source = new Source();
        var local = CreateProperty();
        var resource = CreateProperty();
        var template = CreateProperty();
        var extension = CreateProperty();
        var bound = CreateProperty();
        target.SetValue(local, LiteralText);
        target.Resources[ResourceKey] = InitialText;
        target.SetResourceReference(resource, ResourceKey);
        _ = target.SetTemplateBinding(template, Define(source));
        _ = target.SetTemplateBinding(extension, Define(source), true);
        var clrExpression = target.SetBinding(nameof(ClrTarget.ClrText), Define(source));
        _ = target.SetBinding(bound, Define(source));

        BindingOperations.ClearAllBindings(target);
        source.Value = LaterText;
        target.Resources[ResourceKey] = LaterText;

        await Assert.That(target.GetValue(local)).IsEqualTo(LiteralText);
        await Assert.That(target.GetValue(resource)).IsEqualTo(LaterText);
        await Assert.That(target.GetValue(template)).IsEqualTo(LaterText);
        await Assert.That(target.GetValue(extension)).IsEqualTo(LaterText);
        await Assert.That(target.ClrText).IsEqualTo(LaterText);
        await Assert.That(target.GetValue(bound)).IsNull();
        target.ClearBinding(template);
        target.ClearBinding(extension);
        clrExpression.Dispose();
    }

    /// <summary>Ignores a detached framework expression whose transferred value remains local.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DetachedExpressionDoesNotMakeItsLastValueEligible()
    {
        var target = new FrameworkElement();
        var property = CreateProperty();
        var source = new Source();
        var expression = target.SetBinding(property, Define(source));
        expression.Dispose();

        BindingOperations.ClearAllBindings(target);
        source.Value = LaterText;

        await Assert.That(target.GetValue(property)).IsEqualTo(InitialText);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Retires raw nonvisual expressions while preserving unrelated local values.</summary>
    /// <param name="content">Whether the target is a framework content element.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ClearsDependencyObjectAndContentElementBindings(bool content)
    {
        DependencyObject target = content ? new FrameworkContentElement() : new DependencyObject();
        var first = CreateProperty();
        var second = CreateProperty();
        var plain = CreateProperty();
        var source = new Source();
        _ = BindingOperations.SetBinding(target, first, Define(source));
        _ = BindingOperations.SetBinding(target, second, Define(source));
        target.SetValue(plain, LiteralText);
        await Assert.That(target.GetValue(first)).IsEqualTo(InitialText);
        await Assert.That(target.GetValue(second)).IsEqualTo(InitialText);

        BindingOperations.ClearAllBindings(target);
        source.Value = LaterText;

        await Assert.That(target.GetValue(first)).IsNull();
        await Assert.That(target.GetValue(second)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, first)).IsNull();
        await Assert.That(BindingOperations.GetBindingExpressionBase(target, second)).IsNull();
        await Assert.That(target.GetValue(plain)).IsEqualTo(LiteralText);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Uses the original property batch even when callbacks add bindings and replace captured bindings with plain values.</summary>
    /// <param name="kind">The target storage route.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("element")]
    [Arguments("object")]
    [Arguments("content")]
    public async Task CallbacksKeepNewPropertiesButClearCapturedLiteralReplacements(string kind)
    {
        DependencyObject target = kind switch
        {
            "element" => new FrameworkElement(),
            "content" => new FrameworkContentElement(),
            _ => new DependencyObject(),
        };
        var source = new Source();
        var extra = CreateProperty();
        var properties = new List<DependencyProperty>();
        var armed = false;
        var callbacks = 0;
        var replacements = 0;
        void Reenter(DependencyObject owner, DependencyPropertyChangedEventArgs args)
        {
            if (!armed)
            {
                return;
            }

            armed = false;
            callbacks++;
            foreach (var property in properties)
            {
                if (!ReferenceEquals(property, args.Property) && BindingOperations.IsDataBound(owner, property))
                {
                    owner.SetValue(property, LiteralText);
                    replacements++;
                }
            }

            _ = BindingOperations.SetBinding(owner, extra, Define(source));
        }

        properties.Add(CreateProperty(Reenter));
        properties.Add(CreateProperty(Reenter));
        properties.Add(CreateProperty(Reenter));
        foreach (var property in properties)
        {
            _ = BindingOperations.SetBinding(target, property, Define(source));
        }

        armed = true;
        BindingOperations.ClearAllBindings(target);
        source.Value = LaterText;

        await Assert.That(callbacks).IsEqualTo(1);
        await Assert.That(replacements).IsEqualTo(properties.Count - 1);
        foreach (var property in properties)
        {
            await Assert.That(target.GetValue(property)).IsNull();
            await Assert.That(target.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        }

        await Assert.That(target.GetValue(extra)).IsEqualTo(LaterText);
        await Assert.That(BindingOperations.GetBinding(target, extra)?.Source).IsSameReferenceAs(source);
        BindingOperations.ClearBinding(target, extra);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Clears the attached binding when its initial source getter calls clear-all, matching WPF.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialSourceGetterClearAllRetiresTheAttachedBinding()
    {
        var target = new FrameworkElement();
        var pending = CreateProperty();
        var existing = CreateProperty();
        target.SetValue(pending, LiteralText);
        _ = target.SetBinding(existing, Define(new()));
        object? observed = null;
        object? localAfterClear = null;
        Binding? bindingAfterClear = null;
        BindingExpressionBase? expressionAfterClear = null;
        var invoked = false;
        var callbackCount = 0;
        var source = new CallbackSource(() =>
        {
            callbackCount++;
            if (invoked)
            {
                return;
            }

            invoked = true;
            BindingOperations.ClearAllBindings(target);
            observed = target.GetValue(pending);
            localAfterClear = target.ReadLocalValue(pending);
            bindingAfterClear = BindingOperations.GetBinding(target, pending);
            expressionAfterClear = BindingOperations.GetBindingExpressionBase(target, pending);
        });
        var definition = new Binding(nameof(CallbackSource.Value)) { Source = source };
        await Assert.That(() => target.SetBinding(pending, definition)).Throws<InvalidOperationException>();

        await Assert.That(invoked).IsTrue();
        await Assert.That(callbackCount).IsEqualTo(1);
        await Assert.That(observed).IsNull();
        await Assert.That(localAfterClear).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(bindingAfterClear).IsNull();
        await Assert.That(expressionAfterClear).IsNull();
        await Assert.That(target.GetValue(existing)).IsNull();
        await Assert.That(target.ReadLocalValue(existing)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(BindingOperations.GetBinding(target, existing)).IsNull();
        await Assert.That(target.GetValue(pending)).IsNull();
        await Assert.That(target.ReadLocalValue(pending)).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(BindingOperations.GetBinding(target, pending)).IsNull();
        BindingOperations.ClearAllBindings(target);
    }

    /// <summary>Creates an isolated attached identity with an optional real property callback.</summary>
    /// <param name="callback">The metadata change callback.</param>
    /// <returns>The registered target property.</returns>
    private static DependencyProperty CreateProperty(PropertyChangedCallback? callback = null) => DependencyProperty.RegisterAttached(
        $"ClearAll{Guid.NewGuid():N}",
        typeof(object),
        typeof(BindingOperationsClearAllTests),
        new(null, callback));

    /// <summary>Defines a notifying one-way binding admitted by all target storage routes.</summary>
    /// <param name="source">The source instance.</param>
    /// <returns>The binding definition.</returns>
    private static Binding Define(Source source) => new(nameof(Source.Value)) { Source = source, Mode = BindingMode.OneWay };

    /// <summary>Provides an independent CLR target in the framework binding map.</summary>
    private sealed class ClrTarget : FrameworkElement
    {
        /// <summary>Gets or sets the ordinary CLR property.</summary>
        public string? ClrText { get; set; }
    }

    /// <summary>Exposes a source getter that invokes application code during binding construction.</summary>
    /// <param name="callback">The getter callback.</param>
    private sealed class CallbackSource(Action callback)
    {
        /// <summary>Gets the callback-produced value.</summary>
        public string Value
        {
            get
            {
                callback();
                return InitialText;
            }
        }
    }

    /// <summary>Supplies observable source values and real subscription lifetime evidence.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the live source handler count.</summary>
        public int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the notifying source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        } = InitialText;
    }

    /// <summary>Transfers the only child value through a real aggregate binding.</summary>
    private sealed class FirstValueConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => [value];
    }
}
