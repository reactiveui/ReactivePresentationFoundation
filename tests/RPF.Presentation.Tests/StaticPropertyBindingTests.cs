// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Reflection;
using System.Windows.Data;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a binding whose path starts with a static property needs no source and follows the changes its type announces.</summary>
[NotInParallel]
public sealed class StaticPropertyBindingTests
{
    /// <summary>The path of a binding to one static property.</summary>
    private const string OneStep = "(0)";

    /// <summary>A first value.</summary>
    private const string First = "first";

    /// <summary>A second value, of another length.</summary>
    private const string Second = "second!";

    /// <summary>A number.</summary>
    private const int Number = 7;

    /// <summary>Verifies the binding reads the property without a data context and follows the shared change event of the type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FollowsTheSharedChangeEvent()
    {
        StaticSharedEventHolder.Title = First;
        var element = new FrameworkElement();
        _ = element.SetBinding(FrameworkElement.TagProperty, CreateBinding(typeof(StaticSharedEventHolder).GetProperty(nameof(StaticSharedEventHolder.Title))!));
        var initial = element.Tag;
        StaticSharedEventHolder.Title = Second;
        var changed = element.Tag;
        BindingOperations.ClearBinding(element, FrameworkElement.TagProperty);
        StaticSharedEventHolder.Title = First;
        var listeners = StaticSharedEventHolder.Listeners;

        await Assert.That(initial).IsEqualTo(First);
        await Assert.That(changed).IsEqualTo(Second);
        await Assert.That(element.Tag).IsNull();
        await Assert.That(listeners).IsEqualTo(0);
    }

    /// <summary>Verifies the binding follows an event named after the property, and ignores the data context and the source of the binding.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FollowsTheEventNamedAfterTheProperty()
    {
        StaticNamedEventHolder.Count = 1;
        var element = new FrameworkElement { DataContext = First };
        var binding = CreateBinding(typeof(StaticNamedEventHolder).GetProperty(nameof(StaticNamedEventHolder.Count))!);
        binding.Source = Second;
        _ = element.SetBinding(FrameworkElement.TagProperty, binding);
        var initial = element.Tag;
        StaticNamedEventHolder.Count = Number;
        var changed = element.Tag;

        await Assert.That(initial).IsEqualTo(1);
        await Assert.That(changed).IsEqualTo(Number);
    }

    /// <summary>Verifies a registered change notification is used for a type that has no events, and the path can continue past the static property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FollowsARegisteredNotificationAndContinuesThePath()
    {
        RuntimeTypeRegistry.RegisterStaticPropertyChanged(typeof(RegisteredHolder), RegisteredHolder.Subscribe, RegisteredHolder.Unsubscribe);
        RegisteredHolder.Set(First);
        var element = new FrameworkElement();
        var binding = new Binding { Path = new("(0).Length", typeof(RegisteredHolder).GetProperty(nameof(RegisteredHolder.Text))!) };
        _ = element.SetBinding(FrameworkElement.TagProperty, binding);
        var initial = element.Tag;
        RegisteredHolder.Set(Second);
        var changed = element.Tag;

        await Assert.That(initial).IsEqualTo(First.Length);
        await Assert.That(changed).IsEqualTo(Second.Length);
    }

    /// <summary>Verifies a two-way binding writes the static property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TwoWayBindingWritesTheStaticProperty()
    {
        StaticSharedEventHolder.Title = First;
        var element = new FrameworkElement();
        var binding = CreateBinding(typeof(StaticSharedEventHolder).GetProperty(nameof(StaticSharedEventHolder.Title))!);
        binding.Mode = BindingMode.TwoWay;
        binding.UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged;
        _ = element.SetBinding(FrameworkElement.TagProperty, binding);
        element.SetCurrentValue(FrameworkElement.TagProperty, Second);
        var written = StaticSharedEventHolder.Title;
        BindingOperations.ClearBinding(element, FrameworkElement.TagProperty);

        await Assert.That(written).IsEqualTo(Second);
    }

    /// <summary>Verifies a data trigger of a style can watch a static property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DataTriggerWatchesAStaticProperty()
    {
        StaticSharedEventHolder.Title = First;
        var trigger = new DataTrigger { Binding = CreateBinding(typeof(StaticSharedEventHolder).GetProperty(nameof(StaticSharedEventHolder.Title))!), Value = Second };
        trigger.Setters.Add(new Setter(FrameworkElement.TagProperty, Number));
        var style = new Style(typeof(FrameworkElement));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { Style = style };
        var inactive = element.Tag;
        StaticSharedEventHolder.Title = Second;
        var active = element.Tag;
        StaticSharedEventHolder.Title = First;
        var restored = element.Tag;
        element.Style = null;

        await Assert.That(inactive).IsNull();
        await Assert.That(active).IsEqualTo(Number);
        await Assert.That(restored).IsNull();
    }

    /// <summary>Verifies a setter of a style can take its value from a static property.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleSetterTakesItsValueFromAStaticProperty()
    {
        StaticSharedEventHolder.Title = First;
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.TagProperty, CreateBinding(typeof(StaticSharedEventHolder).GetProperty(nameof(StaticSharedEventHolder.Title))!)));
        var element = new FrameworkElement { Style = style };
        var initial = element.Tag;
        StaticSharedEventHolder.Title = Second;
        var changed = element.Tag;
        element.Style = null;

        await Assert.That(initial).IsEqualTo(First);
        await Assert.That(changed).IsEqualTo(Second);
    }

    /// <summary>Verifies a binding to the high contrast setting follows the desktop, as the styles of WPF's themes expect.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FollowsTheHighContrastSetting()
    {
        var source = new SwitchableHighContrast();
        bool initial;
        bool changed;
        try
        {
            PresentationRuntime.HighContrastSource = source;
            PresentationRuntime.NotifySystemSettingsChanged();
            var element = new FrameworkElement();
            _ = element.SetBinding(FrameworkElement.TagProperty, CreateBinding(typeof(SystemParameters).GetProperty(nameof(SystemParameters.HighContrast))!));
            initial = (bool)element.Tag!;
            source.IsHighContrast = true;
            PresentationRuntime.NotifySystemSettingsChanged();
            changed = (bool)element.Tag!;
            BindingOperations.ClearBinding(element, FrameworkElement.TagProperty);
        }
        finally
        {
            PresentationRuntime.HighContrastSource = null;
            PresentationRuntime.NotifySystemSettingsChanged();
        }

        await Assert.That(initial).IsFalse();
        await Assert.That(changed).IsTrue();
    }

    /// <summary>Verifies the text form of the path, as markup writes it, names the static property and binds to it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TextPathNamesTheStaticProperty()
    {
        StaticSharedEventHolder.Title = First;
        var path = (PropertyPath)new PropertyPathConverter().ConvertFrom(new HolderResolver(), CultureInfo.InvariantCulture, "(Holder.Title)")!;
        var element = new FrameworkElement();
        _ = element.SetBinding(FrameworkElement.TagProperty, new Binding { Path = path });
        var initial = element.Tag;
        StaticSharedEventHolder.Title = Second;
        var changed = element.Tag;
        BindingOperations.ClearBinding(element, FrameworkElement.TagProperty);

        await Assert.That(path.PathParameters[0]).IsSameReferenceAs(typeof(StaticSharedEventHolder).GetProperty(nameof(StaticSharedEventHolder.Title)));
        await Assert.That(initial).IsEqualTo(First);
        await Assert.That(changed).IsEqualTo(Second);
    }

    /// <summary>Creates a binding to a static property.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The binding.</returns>
    private static Binding CreateBinding(PropertyInfo property) => new() { Path = new(OneStep, property) };

    /// <summary>A type without events, whose change notification is registered.</summary>
    private static class RegisteredHolder
    {
        /// <summary>The handlers.</summary>
        private static PropertyChangedEventHandler? _handlers;

        /// <summary>Gets the text.</summary>
        public static string Text { get; private set; } = First;

        /// <summary>Sets the text and tells the handlers.</summary>
        /// <param name="text">The text.</param>
        public static void Set(string text)
        {
            Text = text;
            _handlers?.Invoke(null, new(nameof(Text)));
        }

        /// <summary>Adds a handler.</summary>
        /// <param name="handler">The handler.</param>
        public static void Subscribe(PropertyChangedEventHandler handler) => _handlers += handler;

        /// <summary>Removes a handler.</summary>
        /// <param name="handler">The handler.</param>
        public static void Unsubscribe(PropertyChangedEventHandler handler) => _handlers -= handler;
    }

    /// <summary>A source of the high contrast setting that a test switches.</summary>
    private sealed class SwitchableHighContrast : IHighContrastSource
    {
        /// <inheritdoc/>
        public bool IsHighContrast { get; set; }
    }

    /// <summary>Resolves every type name of a path to the type with the shared change event.</summary>
    private sealed class HolderResolver : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => typeof(StaticSharedEventHolder);
    }
}
