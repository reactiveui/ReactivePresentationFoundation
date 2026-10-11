// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Dynamic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks dynamic indexers against WPF binding behavior.</summary>
[NotInParallel]
public sealed class BindingDynamicIndexerTests
{
    /// <summary>The initial dynamic value.</summary>
    private const string Initial = "initial";

    /// <summary>The changed dynamic value.</summary>
    private const string Changed = "changed";

    /// <summary>The path using a typed argument.</summary>
    private const string TypedPath = "[(0)]";

    /// <summary>The path using a text key.</summary>
    private const string KeyPath = "[key]";

    /// <summary>The unavailable value.</summary>
    private const string Fallback = "fallback";

    /// <summary>Reads, observes, and writes a dynamic indexer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DynamicIndexerReadsNotifiesAndWrites()
    {
        var source = new DynamicSource { Value = Initial };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding("[42]")
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        var initial = target.Text;
        var index = source.LastIndexes![0];
        source.Value = Changed;
        source.Notify("Item");
        var unchanged = target.Text;
        source.Notify("Item[]");
        var changed = target.Text;
        target.SetCurrentValue(TextBox.TextProperty, Initial);
        expression.UpdateSource();

        await Assert.That(initial).IsEqualTo(Initial);
        await Assert.That(index).IsEqualTo("42");
        await Assert.That(unchanged).IsEqualTo(Initial);
        await Assert.That(changed).IsEqualTo(Changed);
        await Assert.That(source.Value).IsEqualTo(Initial);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Preserves the runtime type of a parameterized index argument.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DynamicIndexerPreservesTypedParameter()
    {
        const int Key = 42;
        var source = new DynamicSource { Value = Initial };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
        {
            Source = source,
            Path = new(TypedPath, Key),
        });

        await Assert.That(target.Text).IsEqualTo(Initial);
        await Assert.That(source.LastIndexes![0]).IsEqualTo(Key);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Supplies separate untyped arguments to a dynamic indexer.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DynamicIndexerPreservesMultipleArguments()
    {
        const int ArgumentCount = 2;
        var source = new DynamicSource { Value = Initial };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding("[left,right]") { Source = source });

        await Assert.That(target.Text).IsEqualTo(Initial);
        await Assert.That(source.LastIndexes!.Length).IsEqualTo(ArgumentCount);
        await Assert.That(source.LastIndexes[0]).IsEqualTo("left");
        await Assert.That(source.LastIndexes[1]).IsEqualTo("right");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Uses registered source metadata and a typed key without reflection fallback on a JIT runtime.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredOnlyDynamicIndexerWorksWhenDynamicCodeIsSupported()
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var enabled) ? enabled : RuntimeFeature.IsDynamicCodeSupported;
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DynamicSource));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var source = new DynamicSource { Value = Initial };
            var target = new TextBlock();
            using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding
            {
                Source = source,
                Path = new(TypedPath, "key"),
            });

            await Assert.That(source.LastIndexes).IsNotNull();
            await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
            await Assert.That(target.Text).IsEqualTo(Initial);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>An unavailable getter retains its accessor and reports a fallback.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingDynamicGetterUsesFallbackAndRemainsActive()
    {
        var source = new DynamicSource { AllowGet = false };
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(KeyPath)
        {
            Source = source,
            FallbackValue = Fallback,
        });

        await Assert.That(target.Text).IsEqualTo(Fallback);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A rejected dynamic setter reports a source update error.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RejectedDynamicSetterReportsUpdateError()
    {
        var source = new DynamicSource { Value = Initial, AllowSet = false };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(KeyPath)
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });

        target.SetCurrentValue(TextBox.TextProperty, Changed);
        expression.UpdateSource();

        await Assert.That(source.Value).IsEqualTo(Initial);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateSourceError);
    }

    /// <summary>A rejected dynamic setter supplies its original error to the exception filter and validation.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RejectedDynamicSetterSuppliesUnwrappedValidationError()
    {
        var source = new DynamicSource { Value = Initial, AllowSet = false };
        var target = new TextBox();
        Exception? filtered = null;
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(KeyPath)
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            UpdateSourceExceptionFilter = (_, error) =>
            {
                filtered = error;
                return Changed;
            },
        });

        target.SetCurrentValue(TextBox.TextProperty, Changed);
        expression.UpdateSource();

        await Assert.That(filtered).IsTypeOf<InvalidOperationException>();
        await Assert.That(filtered!.Message).IsEqualTo("Property path is not valid. 'System.Dynamic.DynamicObject+MetaDynamic' does not have a public property named 'Items'.");
        await Assert.That(expression.ValidationError!.Exception).IsSameReferenceAs(filtered);
        await Assert.That(expression.ValidationError.ErrorContent).IsEqualTo(Changed);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateSourceError);
    }

    /// <summary>Critical setter errors retain the DLR invocation wrapper exposed by WPF.</summary>
    /// <param name="wrapInSetter">Whether the application also throws a reflection wrapper.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CriticalDynamicSetterPreservesInvocationWrappers(bool wrapInSetter)
    {
        var source = new DynamicSource { Value = Initial, ThrowSecurity = true, WrapSecurity = wrapInSetter };
        var target = new TextBox();
        var filterCalled = false;
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(KeyPath)
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            ValidatesOnExceptions = true,
            UpdateSourceExceptionFilter = (_, error) =>
            {
                filterCalled = true;
                return error;
            },
        });

        target.SetCurrentValue(TextBox.TextProperty, Changed);
        var failure = await Assert.That(expression.UpdateSource).Throws<TargetInvocationException>();
        var cause = failure!.InnerException;
        if (wrapInSetter)
        {
            await Assert.That(cause).IsTypeOf<TargetInvocationException>();
            cause = cause!.InnerException;
        }

        await Assert.That(cause).IsTypeOf<SecurityException>();
        await Assert.That(filterCalled).IsFalse();
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Critical getter errors retain the DLR invocation wrapper exposed by WPF.</summary>
    /// <param name="wrapInGetter">Whether the application also throws a reflection wrapper.</param>
    /// <returns>The assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CriticalDynamicGetterPreservesInvocationWrappers(bool wrapInGetter)
    {
        var source = new DynamicSource { Value = Initial };
        var target = new TextBox();
        using var expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, new Binding(KeyPath)
        {
            Source = source,
            FallbackValue = Fallback,
        });
        source.ThrowGetterSecurity = true;
        source.WrapSecurity = wrapInGetter;

        var failure = await Assert.That(expression.UpdateTarget).Throws<TargetInvocationException>();
        var cause = failure!.InnerException;
        if (wrapInGetter)
        {
            await Assert.That(cause).IsTypeOf<TargetInvocationException>();
            cause = cause!.InnerException;
        }

        await Assert.That(cause).IsTypeOf<SecurityException>();
        await Assert.That(target.Text).IsEqualTo(Initial);
        await Assert.That(expression.HasError).IsFalse();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>A matching CLR indexer takes precedence over dynamic binding.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MatchingClrIndexerTakesPrecedence()
    {
        var source = new ClrDynamicSource();
        var target = new TextBlock();
        using var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(KeyPath) { Source = source });

        await Assert.That(target.Text).IsEqualTo(Initial);
        await Assert.That(source.DynamicCalls).IsEqualTo(0);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>Exposes both CLR and dynamic indexers.</summary>
    private sealed class ClrDynamicSource : DynamicObject
    {
        /// <summary>Gets the number of dynamic index calls.</summary>
        internal int DynamicCalls { get; private set; }

        /// <summary>Gets a value from the CLR indexer.</summary>
        /// <param name="key">The requested key.</param>
        /// <returns>The indexed value.</returns>
        public string this[string key] => Initial;

        /// <inheritdoc/>
        public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object? result)
        {
            DynamicCalls++;
            result = Changed;
            return true;
        }
    }

    /// <summary>Provides dynamic access without a CLR indexer.</summary>
    private sealed class DynamicSource : DynamicObject, INotifyPropertyChanged
    {
        /// <summary>The application security error text.</summary>
        private const string SecurityMessage = "security boom";

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the indexed value.</summary>
        internal object? Value { get; set; }

        /// <summary>Gets or sets whether the getter succeeds.</summary>
        internal bool AllowGet { get; set; } = true;

        /// <summary>Gets or sets whether the setter succeeds.</summary>
        internal bool AllowSet { get; set; } = true;

        /// <summary>Gets or sets whether writes throw a security exception.</summary>
        internal bool ThrowSecurity { get; set; }

        /// <summary>Gets or sets whether reads throw a security exception.</summary>
        internal bool ThrowGetterSecurity { get; set; }

        /// <summary>Gets or sets whether the application wraps that exception.</summary>
        internal bool WrapSecurity { get; set; }

        /// <summary>Gets the last supplied index arguments.</summary>
        internal object[]? LastIndexes { get; private set; }

        /// <inheritdoc/>
        public override bool TryGetIndex(GetIndexBinder binder, object[] indexes, out object? result)
        {
            LastIndexes = indexes;
            if (ThrowGetterSecurity)
            {
                var exception = new SecurityException(SecurityMessage);
                throw WrapSecurity ? new TargetInvocationException(exception) : exception;
            }

            result = Value;
            return AllowGet;
        }

        /// <inheritdoc/>
        public override bool TrySetIndex(SetIndexBinder binder, object[] indexes, object? value)
        {
            LastIndexes = indexes;
            if (ThrowSecurity)
            {
                var exception = new SecurityException(SecurityMessage);
                throw WrapSecurity ? new TargetInvocationException(exception) : exception;
            }

            if (!AllowSet)
            {
                return false;
            }

            Value = value;
            return true;
        }

        /// <summary>Raises a source notification.</summary>
        /// <param name="name">The changed property.</param>
        internal void Notify(string? name) => PropertyChanged?.Invoke(this, new(name));
    }
}
