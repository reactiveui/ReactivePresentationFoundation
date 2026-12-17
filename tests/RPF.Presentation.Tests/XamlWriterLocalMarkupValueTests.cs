// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Data;
using System.Windows.Markup;
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Exercises markup extensions that install their own dependency-property values.</summary>
[NotInParallel]
public sealed class XamlWriterLocalMarkupValueTests
{
    /// <summary>The independent writer field-discovery switch.</summary>
    private const string FieldReflectionSwitch = "RPF.XamlDependencyPropertyFieldReflectionFallbackEnabled";

    /// <summary>The feature switch shared by registered-only conversion paths.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The writer exposes the real dependency property with registered-only field lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredFieldProvidesDependencyPropertyToMarkupExtension()
    {
        var previous = !AppContext.TryGetSwitch(FieldReflectionSwitch, out var enabled) || enabled;
        RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(DependencyTarget));
        ReflectionFallbackCacheIsolation.SetSwitch(FieldReflectionSwitch, false);
        try
        {
            var target = new DependencyTarget();
            object? captured = null;
            var value = new object();
            WriteValue(target, nameof(DependencyTarget.Value), service =>
            {
                captured = ((IProvideValueTarget)service.GetService(typeof(IProvideValueTarget))!).TargetProperty;
                return value;
            });
            await Assert.That(captured).IsSameReferenceAs(DependencyTarget.ValueProperty);
            await Assert.That(target.Value).IsSameReferenceAs(value);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(FieldReflectionSwitch, previous);
        }
    }

    /// <summary>Registered lookup preserves an ordinary CLR property when no dependency-property field exists.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredFieldLookupPreservesOrdinaryProperty()
    {
        var previous = !AppContext.TryGetSwitch(FieldReflectionSwitch, out var enabled) || enabled;
        RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(ClrTarget));
        ReflectionFallbackCacheIsolation.SetSwitch(FieldReflectionSwitch, false);
        try
        {
            var target = new ClrTarget();
            object? captured = null;
            var value = new object();
            WriteValue(target, nameof(ClrTarget.Value), service =>
            {
                captured = ((IProvideValueTarget)service.GetService(typeof(IProvideValueTarget))!).TargetProperty;
                return value;
            });
            await Assert.That(captured).IsEqualTo(typeof(ClrTarget).GetProperty(nameof(ClrTarget.Value)));
            await Assert.That(target.Value).IsSameReferenceAs(value);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(FieldReflectionSwitch, previous);
        }
    }

    /// <summary>Returned raw values are assigned in either reflection mode.</summary>
    /// <param name="enabled">Whether reflection fallback is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InstalledValueWorksWithEitherReflectionMode(bool enabled)
    {
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var value) ? value : RuntimeFeature.IsDynamicCodeSupported;
        RPF.XamlSchemaMemberRegistry.Register(typeof(DependencyTarget));
        RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(DependencyTarget));
        RPF.XamlSchemaMemberRegistry.Register(typeof(CallbackExtension));
        RPF.XamlSchemaMemberRegistry.Register(typeof(Binding));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, enabled);
        try
        {
            var target = new DependencyTarget();
            var local = new object();
            WriteValue(target, nameof(DependencyTarget.Value), service =>
            {
                var destination = (IProvideValueTarget)service.GetService(typeof(IProvideValueTarget))!;
                ((DependencyObject)destination.TargetObject).SetValue((DependencyProperty)destination.TargetProperty, local);
                return local;
            });
            await Assert.That(target.ReadLocalValue(DependencyTarget.ValueProperty)).IsSameReferenceAs(local);
            await Assert.That(target.Assignments).IsEqualTo(1);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A returned raw value is assigned again even when already installed.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstalledRawValueIsAssignedAgain()
    {
        const int ExpectedCoercions = 2;
        var target = new DependencyTarget();
        var value = new object();
        WriteValue(target, nameof(DependencyTarget.Value), service =>
        {
            var destination = (IProvideValueTarget)service.GetService(typeof(IProvideValueTarget))!;
            ((DependencyObject)destination.TargetObject).SetValue((DependencyProperty)destination.TargetProperty, value);
            return value;
        });
        var raw = target.ReadLocalValue(DependencyTarget.ValueProperty);
        var assignments = target.Assignments;

        await Assert.That(raw).IsSameReferenceAs(value);
        await Assert.That(assignments).IsEqualTo(1);
        await Assert.That(target.Coercions).IsEqualTo(ExpectedCoercions);
    }

    /// <summary>An installed binding retains its identity and responds to later source changes.</summary>
    /// <param name="enabled">Whether reflection fallback is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InstalledBindingIsNotReassignedAndRemainsLive(bool enabled)
    {
        var previous = AppContext.TryGetSwitch(ReflectionSwitch, out var setting) ? setting : RuntimeFeature.IsDynamicCodeSupported;
        RPF.RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Source));
        RPF.XamlSchemaMemberRegistry.Register(typeof(DependencyTarget));
        RPF.XamlDependencyPropertyFieldRegistry.Register(typeof(DependencyTarget));
        RPF.XamlSchemaMemberRegistry.Register(typeof(CallbackExtension));
        RPF.XamlSchemaMemberRegistry.Register(typeof(Binding));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, enabled);
        try
        {
            var target = new DependencyTarget();
            var source = new Source { Value = "initial" };
            WriteBinding(target, source);
            var firstExpression = BindingOperations.GetBindingExpressionBase(target, DependencyTarget.ValueProperty);
            var initial = target.Value;
            source.Value = "updated";
            var updated = target.Value;
            var secondExpression = BindingOperations.GetBindingExpressionBase(target, DependencyTarget.ValueProperty);
            var assignments = target.Assignments;

            await Assert.That(firstExpression).IsNotNull();
            await Assert.That(secondExpression).IsSameReferenceAs(firstExpression);
            await Assert.That(initial).IsEqualTo("initial");
            await Assert.That(updated).IsEqualTo("updated");
            await Assert.That(assignments).IsEqualTo(0);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Values installed on another object or property still need destination assignment.</summary>
    /// <param name="otherObject">Whether to install on another object instead of another property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DifferentDestinationDoesNotSkipAssignment(bool otherObject)
    {
        var target = new DependencyTarget();
        var other = new DependencyTarget();
        var value = new object();
        WriteValue(target, nameof(DependencyTarget.Value), _ =>
        {
            (otherObject ? other : target).SetValue(otherObject ? DependencyTarget.ValueProperty : DependencyTarget.OtherProperty, value);
            return value;
        });
        var raw = target.ReadLocalValue(DependencyTarget.ValueProperty);
        var assignments = target.Assignments;

        await Assert.That(raw).IsSameReferenceAs(value);
        await Assert.That(assignments).IsEqualTo(1);
    }

    /// <summary>Ordinary CLR targets still receive the returned extension value.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClrPropertyReceivesReturnedValue()
    {
        var target = new ClrTarget();
        var value = new object();
        WriteValue(target, nameof(ClrTarget.Value), _ => value);

        await Assert.That(target.Value).IsSameReferenceAs(value);
        await Assert.That(target.Assignments).IsEqualTo(1);
    }

    /// <summary>Writes an extension with a callback into a supplied root.</summary>
    /// <param name="target">The supplied root object.</param>
    /// <param name="memberName">The destination member name.</param>
    /// <param name="callback">The extension's value factory.</param>
    private static void WriteValue(object target, string memberName, Func<IServiceProvider, object> callback)
    {
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = target });
        var rootType = schema.GetXamlType(target.GetType());
        var extensionType = schema.GetXamlType(typeof(CallbackExtension));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(memberName));
        writer.WriteStartObject(extensionType);
        writer.WriteStartMember(extensionType.GetMember(nameof(CallbackExtension.Callback)));
        writer.WriteValue(callback);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>Writes a direct binding extension to a dependency-property target.</summary>
    /// <param name="target">The supplied root object.</param>
    /// <param name="source">The binding source.</param>
    private static void WriteBinding(DependencyTarget target, Source source)
    {
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = target });
        var rootType = schema.GetXamlType(typeof(DependencyTarget));
        var bindingType = schema.GetXamlType(typeof(Binding));
        writer.WriteStartObject(rootType);
        writer.WriteStartMember(rootType.GetMember(nameof(DependencyTarget.Value)));
        writer.WriteStartObject(bindingType);
        writer.WriteStartMember(bindingType.GetMember(nameof(Binding.Path)));
        writer.WriteValue(new PropertyPath(nameof(Source.Value)));
        writer.WriteEndMember();
        writer.WriteStartMember(bindingType.GetMember(nameof(Binding.Source)));
        writer.WriteValue(source);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
    }

    /// <summary>A dependency target with an observable CLR wrapper.</summary>
    public sealed class DependencyTarget : FrameworkElement
    {
        /// <summary>Identifies the primary dependency property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(object), typeof(DependencyTarget), new(null, null, Coerce));

        /// <summary>Identifies a second dependency property.</summary>
        public static readonly DependencyProperty OtherProperty = DependencyProperty.Register(nameof(Other), typeof(object), typeof(DependencyTarget), new(null));

        /// <summary>Gets the number of wrapper assignments.</summary>
        public int Assignments { get; private set; }

        /// <summary>Gets the number of coercion callbacks.</summary>
        public int Coercions { get; private set; }

        /// <summary>Gets or sets the destination value.</summary>
        public object? Value
        {
            get => GetValue(ValueProperty);
            set
            {
                Assignments++;
                SetValue(ValueProperty, value);
            }
        }

        /// <summary>Gets or sets the other dependency property.</summary>
        public object? Other
        {
            get => GetValue(OtherProperty);
            set => SetValue(OtherProperty, value);
        }

        /// <summary>Counts assignment coercion without altering the value.</summary>
        /// <param name="owner">The dependency target.</param>
        /// <param name="value">The candidate value.</param>
        /// <returns>The unmodified value.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            ((DependencyTarget)owner).Coercions++;
            return value;
        }
    }

    /// <summary>An ordinary CLR target with an observable setter.</summary>
    public sealed class ClrTarget
    {
        /// <summary>Gets the number of assignments.</summary>
        public int Assignments { get; private set; }

        /// <summary>Gets or sets the destination value.</summary>
        public object? Value
        {
            get;
            set
            {
                Assignments++;
                field = value;
            }
        }
    }

    /// <summary>An extension that delegates its evaluation to the test.</summary>
    public sealed class CallbackExtension : MarkupExtension
    {
        /// <summary>Gets or sets the extension's value factory.</summary>
        public Func<IServiceProvider, object>? Callback { get; set; }

        /// <inheritdoc/>
        public override object ProvideValue(IServiceProvider serviceProvider) => Callback!(serviceProvider);
    }

    /// <summary>A change-notifying binding source.</summary>
    public sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the current source value.</summary>
        public string? Value
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        }
    }
}
